using System.Globalization;
using System.Text.Json;
using Quizzard.Api.Rooms;
using StackExchange.Redis;

namespace Quizzard.Api.Game;

public static class GamePhase
{
    public const string Lobby = RoomStore.LobbyPhase;
    public const string Question = "question";
    public const string Reveal = "reveal";
    public const string Scoreboard = "scoreboard";
    public const string Podium = "podium";
}

/// <summary>Oyun için saklanan soru; doğru cevabı içerdiği için istemciye bu hâliyle gitmez.</summary>
public sealed record StoredQuestion(Guid Id, string Category, string Text, IReadOnlyList<string> Choices, int CorrectIndex);

public sealed record StoredAnswer(int Choice, int Points);

/// <summary>Odanın oyun durumu (oda hash'inden okunur).</summary>
public sealed record GameState(
    string Phase,
    Guid PackId,
    int QuestionIndex,
    int QuestionCount,
    DateTimeOffset StartedAt,
    DateTimeOffset EndsAt);

public enum StartGameStatus
{
    Started,
    AlreadyStarted,
    NoPlayers,
}

public enum SubmitAnswerStatus
{
    Accepted,
    NotAccepting,
    TimeUp,
    NotAPlayer,
    AlreadyAnswered,
}

public sealed record SubmitAnswerResult(SubmitAnswerStatus Status, int Answered = 0, int Players = 0);

/// <summary>
/// Oyun durumu Redis'te, odanın anahtarlarının yanında (aynı hash tag, aynı TTL):
/// <list type="bullet">
///   <item><c>room:{KOD}</c> — oda hash'ine eklenen alanlar: <c>questionIndex</c>, <c>questionCount</c>,
///         <c>questionStartedAt</c>, <c>questionEndsAt</c> (unix ms), <c>answered:{i}</c> (sayaç)</item>
///   <item><c>room:{KOD}:questions</c> — list: bu oyunun soruları sırayla (<see cref="StoredQuestion"/>, JSON)</item>
///   <item><c>room:{KOD}:answers</c> — hash: <c>{soru}:{oyuncu}</c> → <see cref="StoredAnswer"/> (JSON)</item>
///   <item><c>room:{KOD}:scores</c> — hash: oyuncu → toplam puan</item>
/// </list>
/// Aşama geçişleri koşullu transaction'dır (beklenen aşama + soru numarası): host "Sonraki"ye iki kez
/// bassa ya da zamanlayıcı ile son cevap aynı anda gelse bile geçiş bir kez olur.
/// </summary>
public sealed class GameStore(IConnectionMultiplexer redis)
{
    /// <summary>
    /// Tek cevap hakkı ve süre kontrolü atomik: aşama, soru numarası, bitiş anı, oyunculuk ve "daha önce
    /// cevapladı mı" aynı anda kontrol edilir; cevap ve puan aynı anda yazılır.
    /// </summary>
    private const string SubmitScript = """
        if redis.call('HGET', KEYS[1], 'phase') ~= 'question' or redis.call('HGET', KEYS[1], 'questionIndex') ~= ARGV[1] then return {-1, 0} end
        if tonumber(ARGV[3]) > tonumber(redis.call('HGET', KEYS[1], 'questionEndsAt')) then return {-2, 0} end
        if redis.call('HEXISTS', KEYS[2], ARGV[2]) == 0 then return {-3, 0} end
        if redis.call('HSETNX', KEYS[3], ARGV[1] .. ':' .. ARGV[2], ARGV[4]) == 0 then return {-4, 0} end
        redis.call('HINCRBY', KEYS[4], ARGV[2], ARGV[5])
        local answered = redis.call('HINCRBY', KEYS[1], 'answered:' .. ARGV[1], 1)
        return {answered, redis.call('HLEN', KEYS[2])}
        """;

    public static RedisKey QuestionsKey(string code) => $"room:{{{code}}}:questions";
    public static RedisKey AnswersKey(string code) => $"room:{{{code}}}:answers";
    public static RedisKey ScoresKey(string code) => $"room:{{{code}}}:scores";

    public async Task<GameState?> GetStateAsync(string code)
    {
        var room = (await redis.GetDatabase().HashGetAllAsync(RoomStore.RoomKey(code))).ToStringDictionary();
        if (room.Count == 0)
        {
            return null;
        }

        return new GameState(
            room["phase"],
            Guid.Parse(room["packId"]),
            ReadInt(room, "questionIndex"),
            ReadInt(room, "questionCount"),
            ReadTime(room, "questionStartedAt"),
            ReadTime(room, "questionEndsAt"));
    }

    /// <summary>Lobiden ilk soruya: sorular yazılır, ilk sorunun saati başlar. En az bir oyuncu gerekir.</summary>
    public async Task<StartGameStatus> StartAsync(
        string code, IReadOnlyList<StoredQuestion> questions, DateTimeOffset startedAt, DateTimeOffset endsAt)
    {
        var db = redis.GetDatabase();
        var transaction = db.CreateTransaction();
        transaction.AddCondition(Condition.HashEqual(RoomStore.RoomKey(code), "phase", GamePhase.Lobby));
        transaction.AddCondition(Condition.HashLengthGreaterThan(RoomStore.PlayersKey(code), 0));
        _ = transaction.KeyDeleteAsync([QuestionsKey(code), AnswersKey(code), ScoresKey(code)]);
        _ = transaction.ListRightPushAsync(
            QuestionsKey(code), [.. questions.Select(q => (RedisValue)JsonSerializer.Serialize(q))]);
        _ = transaction.HashSetAsync(RoomStore.RoomKey(code),
        [
            new HashEntry("phase", GamePhase.Question),
            new HashEntry("questionIndex", 0),
            new HashEntry("questionCount", questions.Count),
            new HashEntry("questionStartedAt", startedAt.ToUnixTimeMilliseconds()),
            new HashEntry("questionEndsAt", endsAt.ToUnixTimeMilliseconds()),
        ]);
        Touch(transaction, code);

        if (await transaction.ExecuteAsync())
        {
            return StartGameStatus.Started;
        }

        var phase = (string?)await db.HashGetAsync(RoomStore.RoomKey(code), "phase");
        return phase == GamePhase.Lobby ? StartGameStatus.NoPlayers : StartGameStatus.AlreadyStarted;
    }

    /// <summary>Skor tablosundan bir sonraki soruya geçer ve o sorunun saatini başlatır.</summary>
    public Task<bool> StartQuestionAsync(string code, int index, DateTimeOffset startedAt, DateTimeOffset endsAt) =>
        TransitionAsync(code, GamePhase.Scoreboard, index - 1, GamePhase.Question,
        [
            new HashEntry("questionIndex", index),
            new HashEntry("questionStartedAt", startedAt.ToUnixTimeMilliseconds()),
            new HashEntry("questionEndsAt", endsAt.ToUnixTimeMilliseconds()),
        ]);

    /// <summary>Aşama <paramref name="from"/> ve soru <paramref name="index"/> ise <paramref name="to"/>'ya geçer.</summary>
    public async Task<bool> TransitionAsync(
        string code, string from, int index, string to, HashEntry[]? extra = null)
    {
        var transaction = redis.GetDatabase().CreateTransaction();
        transaction.AddCondition(Condition.HashEqual(RoomStore.RoomKey(code), "phase", from));
        transaction.AddCondition(Condition.HashEqual(RoomStore.RoomKey(code), "questionIndex", index));
        _ = transaction.HashSetAsync(RoomStore.RoomKey(code), [new HashEntry("phase", to), .. extra ?? []]);
        Touch(transaction, code);
        return await transaction.ExecuteAsync();
    }

    /// <summary>Podyumdan lobiye: oyunun bütün izleri silinir, oyuncular kalır. Aşama podyum değilse false.</summary>
    public async Task<bool> ResetToLobbyAsync(string code, int questionCount, Guid packId, string packTitle)
    {
        RedisValue[] gameFields =
        [
            "questionIndex", "questionCount", "questionStartedAt", "questionEndsAt",
            .. Enumerable.Range(0, questionCount).Select(i => (RedisValue)$"answered:{i}"),
        ];

        var transaction = redis.GetDatabase().CreateTransaction();
        transaction.AddCondition(Condition.HashEqual(RoomStore.RoomKey(code), "phase", GamePhase.Podium));
        _ = transaction.KeyDeleteAsync([QuestionsKey(code), AnswersKey(code), ScoresKey(code)]);
        _ = transaction.HashDeleteAsync(RoomStore.RoomKey(code), gameFields);
        _ = transaction.HashSetAsync(RoomStore.RoomKey(code),
        [
            new HashEntry("phase", GamePhase.Lobby),
            new HashEntry("packId", packId.ToString()),
            new HashEntry("packTitle", packTitle),
        ]);
        Touch(transaction, code);
        return await transaction.ExecuteAsync();
    }

    public async Task<StoredQuestion?> GetQuestionAsync(string code, int index)
    {
        var json = (string?)await redis.GetDatabase().ListGetByIndexAsync(QuestionsKey(code), index);
        return json is null ? null : JsonSerializer.Deserialize<StoredQuestion>(json);
    }

    public async Task<SubmitAnswerResult> SubmitAnswerAsync(
        string code, int index, Guid playerId, StoredAnswer answer, DateTimeOffset now)
    {
        var result = (RedisResult[])(await redis.GetDatabase().ScriptEvaluateAsync(
            SubmitScript,
            [RoomStore.RoomKey(code), RoomStore.PlayersKey(code), AnswersKey(code), ScoresKey(code)],
            [index, playerId.ToString(), now.ToUnixTimeMilliseconds(), JsonSerializer.Serialize(answer), answer.Points]))!;

        var first = (int)result[0];
        return first switch
        {
            -1 => new SubmitAnswerResult(SubmitAnswerStatus.NotAccepting),
            -2 => new SubmitAnswerResult(SubmitAnswerStatus.TimeUp),
            -3 => new SubmitAnswerResult(SubmitAnswerStatus.NotAPlayer),
            -4 => new SubmitAnswerResult(SubmitAnswerStatus.AlreadyAnswered),
            _ => new SubmitAnswerResult(SubmitAnswerStatus.Accepted, first, (int)result[1]),
        };
    }

    /// <summary>Bir sorunun cevapları, oyuncu kimliğine göre.</summary>
    public async Task<Dictionary<Guid, StoredAnswer>> GetAnswersAsync(string code, int index)
    {
        var prefix = $"{index}:";
        var answers = new Dictionary<Guid, StoredAnswer>();
        foreach (var entry in await redis.GetDatabase().HashGetAllAsync(AnswersKey(code)))
        {
            var field = entry.Name.ToString();
            if (field.StartsWith(prefix, StringComparison.Ordinal))
            {
                answers[Guid.Parse(field[prefix.Length..])] = JsonSerializer.Deserialize<StoredAnswer>(entry.Value.ToString())!;
            }
        }

        return answers;
    }

    public async Task<Dictionary<Guid, int>> GetScoresAsync(string code) =>
        (await redis.GetDatabase().HashGetAllAsync(ScoresKey(code)))
            .ToDictionary(e => Guid.Parse(e.Name.ToString()), e => (int)e.Value);

    // Oyun sürdükçe oda silinmesin: her geçişte bütün anahtarların süresi yenilenir.
    private static void Touch(ITransaction transaction, string code)
    {
        RedisKey[] keys =
        [
            RoomStore.RoomKey(code), RoomStore.PlayersKey(code), RoomStore.NicknamesKey(code), RoomStore.OnlineKey(code),
            QuestionsKey(code), AnswersKey(code), ScoresKey(code),
        ];
        foreach (var key in keys)
        {
            _ = transaction.KeyExpireAsync(key, RoomStore.IdleTtl);
        }
    }

    private static int ReadInt(Dictionary<string, string> room, string field) =>
        room.TryGetValue(field, out var value) ? int.Parse(value, CultureInfo.InvariantCulture) : 0;

    private static DateTimeOffset ReadTime(Dictionary<string, string> room, string field) =>
        room.TryGetValue(field, out var value)
            ? DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(value, CultureInfo.InvariantCulture))
            : default;
}
