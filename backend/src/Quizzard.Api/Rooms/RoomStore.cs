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

/// <summary>Redis'te saklanan oyuncu kaydı. Token'ın kendisi değil, hash'i tutulur.</summary>
internal sealed record StoredPlayer(string Nickname, string TokenHash, DateTimeOffset JoinedAt);

/// <summary>
/// Odaların Redis'teki durumu (bkz. ADR 0003). Anahtar düzeni, KOD oda kodu olmak üzere:
/// <list type="bullet">
///   <item><c>room:{KOD}</c> — hash: <c>packId</c>, <c>packTitle</c>, <c>hostTokenHash</c>, <c>phase</c>, <c>createdAt</c></item>
///   <item><c>room:{KOD}:players</c> — hash: oyuncu kimliği → <see cref="StoredPlayer"/> (JSON)</item>
///   <item><c>room:{KOD}:nicknames</c> — hash: küçük harfe çevrilmiş takma ad → oyuncu kimliği</item>
///   <item><c>room:{KOD}:online</c> — hash: oyuncu kimliği → açık hub bağlantısı sayısı (yalnızca bağlı olanlar)</item>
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

    /// <summary>
    /// Bağlantı sayacı: aynı oyuncu iki sekmeden bağlı olabilir; sayı 0'a inince oyuncu "kopuk" sayılır ve
    /// alan silinir. Artırma, silme ve süre yenileme tek betikte: arada başka bir bağlantı araya giremez.
    /// </summary>
    private const string PresenceScript = """
        local n = redis.call('HINCRBY', KEYS[1], ARGV[1], ARGV[2])
        if n <= 0 then redis.call('HDEL', KEYS[1], ARGV[1]) end
        redis.call('EXPIRE', KEYS[1], ARGV[3])
        return n
        """;

    public static RedisKey RoomKey(string code) => $"room:{{{code}}}";
    public static RedisKey PlayersKey(string code) => $"room:{{{code}}}:players";
    public static RedisKey NicknamesKey(string code) => $"room:{{{code}}}:nicknames";
    public static RedisKey OnlineKey(string code) => $"room:{{{code}}}:online";

    /// <summary>Oyuncunun bir bağlantısı açıldı. Oyuncu bununla "bağlı" hâle geldiyse <c>true</c>.</summary>
    public async Task<bool> PlayerConnectedAsync(string code, Guid playerId) =>
        await ChangePresenceAsync(code, playerId, +1) == 1;

    /// <summary>Oyuncunun bir bağlantısı kapandı. Oyuncunun hiç bağlantısı kalmadıysa <c>true</c>.</summary>
    public async Task<bool> PlayerDisconnectedAsync(string code, Guid playerId) =>
        await ChangePresenceAsync(code, playerId, -1) <= 0;

    /// <summary>Şu an en az bir açık bağlantısı olan oyuncular.</summary>
    public async Task<HashSet<Guid>> GetConnectedPlayersAsync(string code) =>
        [.. (await redis.GetDatabase().HashKeysAsync(OnlineKey(code))).Select(k => Guid.Parse(k.ToString()))];

    private async Task<long> ChangePresenceAsync(string code, Guid playerId, int delta) =>
        (long)(await redis.GetDatabase().ScriptEvaluateAsync(
            PresenceScript, [OnlineKey(code)], [playerId.ToString(), delta, (long)IdleTtl.TotalSeconds]));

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
        var onlineTask = db.HashKeysAsync(OnlineKey(code));
        await Task.WhenAll(roomTask, playersTask, onlineTask);

        var room = roomTask.Result.ToStringDictionary();
        if (room.Count == 0)
        {
            return null;
        }

        var online = onlineTask.Result.Select(k => k.ToString()).ToHashSet();
        var players = playersTask.Result
            .Select(e => (Id: Guid.Parse(e.Name.ToString()), Player: JsonSerializer.Deserialize<StoredPlayer>(e.Value.ToString())!))
            .OrderBy(p => p.Player.JoinedAt)
            .Select(p => new LobbyPlayer(p.Id, p.Player.Nickname, online.Contains(p.Id.ToString())))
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
        _ = transaction.HashDeleteAsync(OnlineKey(code), playerId.ToString());
        return await transaction.ExecuteAsync();
    }

    // Sabit sürede karşılaştırma: eşleşmeyen ilk karaktere kadar geçen süre bir ipucu vermesin.
    private static bool HashesEqual(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    /// <summary>Takma adların aynılığı büyük/küçük harfe bakmadan, Türkçe kurallarıyla karşılaştırılır.</summary>
    internal static string NicknameKey(string nickname) => nickname.ToLower(Turkish);
}
