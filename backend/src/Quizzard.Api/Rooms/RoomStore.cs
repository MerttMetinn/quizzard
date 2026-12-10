using System.Globalization;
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

/// <summary>Redis'te saklanan oyuncu kaydı. Token'ın kendisi değil, hash'i tutulur.</summary>
internal sealed record StoredPlayer(string Nickname, string TokenHash, DateTimeOffset JoinedAt);

/// <summary>
/// Odaların Redis'teki durumu (bkz. ADR 0003). Anahtar düzeni, KOD oda kodu olmak üzere:
/// <list type="bullet">
///   <item><c>room:{KOD}</c> — hash: <c>packId</c>, <c>hostTokenHash</c>, <c>phase</c>, <c>createdAt</c></item>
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
    public async Task<(string Code, string HostToken)> CreateAsync(Guid packId)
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

    /// <summary>Takma adların aynılığı büyük/küçük harfe bakmadan, Türkçe kurallarıyla karşılaştırılır.</summary>
    internal static string NicknameKey(string nickname) => nickname.ToLower(Turkish);
}
