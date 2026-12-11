using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StackExchange.Redis;

namespace Quizzard.Api.Rooms;

public enum JoinRoomStatus
{
    Joined,
    RoomNotFound,
    GameStarted,
    RoomFull,
    NicknameTaken,
}

public sealed record JoinRoomResult(JoinRoomStatus Status, Guid PlayerId = default, string? PlayerToken = null);

public enum RoomRole
{
    Host,
    Player,
}

/// <summary>Token'ı doğrulanmış bağlantının kim olduğu: hangi odanın host'u ya da hangi oyuncusu.</summary>
public sealed record RoomIdentity(string Code, RoomRole Role, Guid? PlayerId = null);

public enum StartGameStatus
{
    Started,
    RoomNotFound,
    AlreadyStarted,
    NoPlayers,
}

/// <summary>Redis'te saklanan oyuncu kaydı. Token'ın kendisi değil, hash'i tutulur.</summary>
internal sealed record StoredPlayer(string Nickname, string TokenHash, DateTimeOffset JoinedAt);

/// <summary>
/// Odaların Redis'teki durumu (bkz. ADR 0003). Anahtar düzeni, KOD oda kodu olmak üzere:
/// <list type="bullet">
///   <item><c>room:{KOD}</c> — hash: <c>packId</c>, <c>packTitle</c>, <c>hostTokenHash</c>, <c>phase</c>, <c>createdAt</c></item>
///   <item><c>room:{KOD}:players</c> — hash: oyuncu kimliği → <see cref="StoredPlayer"/> (JSON)</item>
///   <item><c>room:{KOD}:nicknames</c> — hash: küçük harfe çevrilmiş takma ad → oyuncu kimliği</item>
/// </list>
/// Süslü parantez Redis "hash tag"idir: bir odanın üç anahtarı Redis Cluster'da da aynı düğüme düşer,
/// böylece tek bir betikte birlikte işlenebilir. Üç anahtar da <see cref="IdleTtl"/> sonra kendiliğinden
/// silinir; odada her hareket (ör. katılım) süreyi yeniler.
/// </summary>
public sealed class RoomStore(IConnectionMultiplexer redis, TimeProvider clock)
{
    public static readonly TimeSpan IdleTtl = TimeSpan.FromMinutes(30);
    public const int MaxPlayers = 10;
    public const string LobbyPhase = "lobby";
    public const string PlayingPhase = "playing";

    private const int MaxCodeAttempts = 5;

    // Türkçe kurallarıyla küçük harf: "AYŞE" → "ayşe", "IŞIK" → "ışık", "İPEK" → "ipek".
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// Katılım kontrolleri ve kaydı tek bir Lua betiğinde: Redis betiği baştan sona başka komut araya
    /// girmeden (atomik) çalıştırır. Ayrı komutlarla yapsaydık, aynı anda katılan iki kişi aynı takma adı
    /// ya da odadaki son yeri birlikte "boş" görebilirdi.
    /// </summary>
    private const string JoinScript = """
        if redis.call('EXISTS', KEYS[1]) == 0 then return 'not_found' end
        if redis.call('HGET', KEYS[1], 'phase') ~= ARGV[6] then return 'started' end
        if redis.call('HLEN', KEYS[2]) >= tonumber(ARGV[4]) then return 'full' end
        if redis.call('HSETNX', KEYS[3], ARGV[2], ARGV[1]) == 0 then return 'nickname_taken' end
        redis.call('HSET', KEYS[2], ARGV[1], ARGV[3])
        for i = 1, 3 do redis.call('EXPIRE', KEYS[i], ARGV[5]) end
        return 'ok'
        """;

    public static RedisKey RoomKey(string code) => $"room:{{{code}}}";
    public static RedisKey PlayersKey(string code) => $"room:{{{code}}}:players";
    public static RedisKey NicknamesKey(string code) => $"room:{{{code}}}:nicknames";

    /// <summary>Yeni oda açar; dönen host token'ı yalnızca çağırana verilir, Redis'te hash'i durur.</summary>
    public async Task<(string Code, string HostToken)> CreateAsync(Guid packId, string packTitle)
    {
        var db = redis.GetDatabase();
        var hostToken = RoomSecrets.NewToken();

        for (var attempt = 0; attempt < MaxCodeAttempts; attempt++)
        {
            var code = RoomSecrets.NewCode();
            var key = RoomKey(code);

            // Koşullu transaction: anahtar yoksa yaz. Kod başka bir açık odaya aitse hiçbir şey yazılmaz,
            // yeni kodla tekrar denenir (887 milyon kodda pratikte neredeyse hiç olmaz).
            var transaction = db.CreateTransaction();
            transaction.AddCondition(Condition.KeyNotExists(key));
            _ = transaction.HashSetAsync(key,
            [
                new HashEntry("packId", packId.ToString()),
                new HashEntry("packTitle", packTitle),
                new HashEntry("hostTokenHash", RoomSecrets.Hash(hostToken)),
                new HashEntry("phase", LobbyPhase),
                new HashEntry("createdAt", clock.GetUtcNow().ToString("O")),
            ]);
            _ = transaction.KeyExpireAsync(key, IdleTtl);

            if (await transaction.ExecuteAsync())
            {
                return (code, hostToken);
            }
        }

        throw new InvalidOperationException("Boş oda kodu bulunamadı.");
    }

    public async Task<JoinRoomResult> JoinAsync(string code, string nickname)
    {
        var playerId = Guid.CreateVersion7();
        var playerToken = RoomSecrets.NewToken();
        var player = new StoredPlayer(nickname, RoomSecrets.Hash(playerToken), clock.GetUtcNow());

        var result = (string?)await redis.GetDatabase().ScriptEvaluateAsync(
            JoinScript,
            [RoomKey(code), PlayersKey(code), NicknamesKey(code)],
            [
                playerId.ToString(),
                NicknameKey(nickname),
                JsonSerializer.Serialize(player),
                MaxPlayers,
                (long)IdleTtl.TotalSeconds,
                LobbyPhase,
            ]);

        return result switch
        {
            "ok" => new JoinRoomResult(JoinRoomStatus.Joined, playerId, playerToken),
            "not_found" => new JoinRoomResult(JoinRoomStatus.RoomNotFound),
            "started" => new JoinRoomResult(JoinRoomStatus.GameStarted),
            "full" => new JoinRoomResult(JoinRoomStatus.RoomFull),
            "nickname_taken" => new JoinRoomResult(JoinRoomStatus.NicknameTaken),
            _ => throw new InvalidOperationException($"Beklenmeyen betik sonucu: {result}"),
        };
    }

    /// <summary>
    /// Token'ın bu odanın host'una mı, bir oyuncusuna mı ait olduğunu bulur; hiçbirine değilse <c>null</c>.
    /// Oyuncu token'ında odadaki (en fazla 10) oyuncunun hash'leri tek tek karşılaştırılır.
    /// </summary>
    public async Task<RoomIdentity?> AuthenticateAsync(string code, string token)
    {
        var db = redis.GetDatabase();
        var hash = RoomSecrets.Hash(token);

        var hostHash = (string?)await db.HashGetAsync(RoomKey(code), "hostTokenHash");
        if (hostHash is null)
        {
            return null;
        }

        if (HashesEqual(hostHash, hash))
        {
            return new RoomIdentity(code, RoomRole.Host);
        }

        foreach (var entry in await db.HashGetAllAsync(PlayersKey(code)))
        {
            var player = JsonSerializer.Deserialize<StoredPlayer>(entry.Value.ToString())!;
            if (HashesEqual(player.TokenHash, hash))
            {
                return new RoomIdentity(code, RoomRole.Player, Guid.Parse(entry.Name.ToString()));
            }
        }

        return null;
    }

    /// <summary>Lobinin anlık görüntüsü; oda yoksa (ya da süresi dolduysa) <c>null</c>.</summary>
    public async Task<LobbyState?> GetLobbyAsync(string code)
    {
        var db = redis.GetDatabase();
        var roomTask = db.HashGetAllAsync(RoomKey(code));
        var playersTask = db.HashGetAllAsync(PlayersKey(code));
        await Task.WhenAll(roomTask, playersTask);

        var room = roomTask.Result.ToStringDictionary();
        if (room.Count == 0)
        {
            return null;
        }

        var players = playersTask.Result
            .Select(e => (Id: Guid.Parse(e.Name.ToString()), Player: JsonSerializer.Deserialize<StoredPlayer>(e.Value.ToString())!))
            .OrderBy(p => p.Player.JoinedAt)
            .Select(p => new LobbyPlayer(p.Id, p.Player.Nickname))
            .ToList();

        return new LobbyState(
            code,
            room.GetValueOrDefault("packTitle", ""),
            room["phase"],
            MaxPlayers,
            players);
    }

    /// <summary>
    /// Oyuncuyu lobiden çıkarır: kaydı ve takma adı silinir, token'ı artık hiçbir şey açmaz.
    /// Takma ad serbest kalır; çıkarılan kişi yeni bir kimlikle tekrar katılabilir (yasaklama değil).
    /// </summary>
    public async Task<bool> KickAsync(string code, Guid playerId)
    {
        var db = redis.GetDatabase();
        var json = (string?)await db.HashGetAsync(PlayersKey(code), playerId.ToString());
        if (json is null)
        {
            return false;
        }

        var player = JsonSerializer.Deserialize<StoredPlayer>(json)!;
        var transaction = db.CreateTransaction();
        // Oyun başladıktan sonra lobi kuralı geçmez; ayrıca arada başka biri silmişse ikinci kez silinmez.
        transaction.AddCondition(Condition.HashEqual(RoomKey(code), "phase", LobbyPhase));
        transaction.AddCondition(Condition.HashExists(PlayersKey(code), playerId.ToString()));
        _ = transaction.HashDeleteAsync(PlayersKey(code), playerId.ToString());
        _ = transaction.HashDeleteAsync(NicknamesKey(code), NicknameKey(player.Nickname));
        return await transaction.ExecuteAsync();
    }

    /// <summary>Lobideki odayı oyuna geçirir; en az bir oyuncu gerekir. Sonrasında kimse katılamaz.</summary>
    public async Task<StartGameStatus> StartAsync(string code)
    {
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();
        transaction.AddCondition(Condition.HashEqual(RoomKey(code), "phase", LobbyPhase));
        transaction.AddCondition(Condition.HashLengthGreaterThan(PlayersKey(code), 0));
        _ = transaction.HashSetAsync(RoomKey(code), "phase", PlayingPhase);
        foreach (var key in new[] { RoomKey(code), PlayersKey(code), NicknamesKey(code) })
        {
            _ = transaction.KeyExpireAsync(key, IdleTtl);
        }

        if (await transaction.ExecuteAsync())
        {
            return StartGameStatus.Started;
        }

        // Koşul tutmadı: nedenini kullanıcıya doğru söyleyebilmek için bakıyoruz.
        var phase = (string?)await db.HashGetAsync(RoomKey(code), "phase");
        return phase switch
        {
            null => StartGameStatus.RoomNotFound,
            LobbyPhase => StartGameStatus.NoPlayers,
            _ => StartGameStatus.AlreadyStarted,
        };
    }

    // Sabit sürede karşılaştırma: eşleşmeyen ilk karaktere kadar geçen süre bir ipucu vermesin.
    private static bool HashesEqual(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    /// <summary>Takma adların aynılığı büyük/küçük harfe bakmadan, Türkçe kurallarıyla karşılaştırılır.</summary>
    internal static string NicknameKey(string nickname) => nickname.ToLower(Turkish);
}
