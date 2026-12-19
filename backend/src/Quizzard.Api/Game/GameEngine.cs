using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quizzard.Api.Data;
using Quizzard.Api.Rooms;

namespace Quizzard.Api.Game;

/// <summary>
/// Oyunun durum makinesi: Lobi → Soru → Cevap gösterimi → Ara skor → … → Podyum.
/// Soru aşaması sunucu zamanlayıcısıyla (ya da herkes cevaplayınca) biter; sonraki adımları host ilerletir.
/// Durum Redis'te (<see cref="GameStore"/>); burada yalnızca o soruya ait zamanlayıcı bellekte tutulur.
/// Bu yüzden zamanlayıcı tek API instance'ı varsayar (ADR 0003, karar 6).
/// </summary>
public sealed class GameEngine(
    RoomStore rooms,
    GameStore games,
    IHubContext<GameHub, IGameClient> hub,
    TimeProvider clock,
    IServiceScopeFactory scopes,
    IOptions<GameOptions> options,
    ILogger<GameEngine> logger) : IDisposable
{
    private readonly TimeSpan _questionDuration = options.Value.QuestionDuration;
    private readonly ConcurrentDictionary<string, ITimer> _timers = new();

    public async Task StartAsync(string code)
    {
        var state = await games.GetStateAsync(code) ?? throw new HubException("Oda bulunamadı.");
        if (state.Phase != GamePhase.Lobby)
        {
            throw new HubException("Oyun zaten başladı.");
        }

        var questions = await LoadQuestionsAsync(state.PackId);
        var startedAt = clock.GetUtcNow();
        var endsAt = startedAt + _questionDuration;

        switch (await games.StartAsync(code, questions, startedAt, endsAt))
        {
            case StartGameStatus.NoPlayers:
                throw new HubException("Başlatmak için en az bir oyuncu gerekli.");
            case StartGameStatus.AlreadyStarted:
                throw new HubException("Oyun zaten başladı.");
        }

        if (await rooms.GetLobbyAsync(code) is { } lobby)
        {
            await Room(code).LobbyUpdated(lobby);
        }

        await AnnounceQuestionAsync(code, 0, questions[0], questions.Count, startedAt, endsAt);
    }

    public async Task SubmitAnswerAsync(string code, Guid playerId, int questionIndex, int choice)
    {
        var state = await games.GetStateAsync(code);
        if (state is null || state.Phase != GamePhase.Question || state.QuestionIndex != questionIndex)
        {
            throw new HubException("Bu soru için cevap kabul edilmiyor.");
        }

        var question = await games.GetQuestionAsync(code, questionIndex)
            ?? throw new HubException("Bu soru için cevap kabul edilmiyor.");
        if (choice < 0 || choice >= question.Choices.Count)
        {
            throw new HubException("Geçersiz şık.");
        }

        // Süre, cevabın sunucuya ulaştığı andan ölçülür.
        var now = clock.GetUtcNow();
        var correct = choice == question.CorrectIndex;
        var points = GameRules.Points(correct, now - state.StartedAt, state.EndsAt - state.StartedAt);

        var result = await games.SubmitAnswerAsync(code, questionIndex, playerId, new StoredAnswer(choice, points), now);
        switch (result.Status)
        {
            case SubmitAnswerStatus.NotAccepting:
                throw new HubException("Bu soru için cevap kabul edilmiyor.");
            case SubmitAnswerStatus.TimeUp:
                throw new HubException("Süre doldu.");
            case SubmitAnswerStatus.NotAPlayer:
                throw new HubException("Bu odada oyuncu değilsin.");
            case SubmitAnswerStatus.AlreadyAnswered:
                throw new HubException("Bu soruyu zaten cevapladın.");
        }

        await Room(code).AnswerProgress(new AnswerProgress(questionIndex, playerId, result.Answered, result.Players));
        if (result.Answered >= result.Players || await AllConnectedAnsweredAsync(code, questionIndex))
        {
            await EndQuestionAsync(code, questionIndex);
        }
    }

    /// <summary>
    /// Bir oyuncunun bağlantısı koptu: kalan bağlı oyuncuların hepsi zaten cevapladıysa soru beklemeden kapanır.
    /// Kopan oyuncunun puanı ve kaydı durur; dönünce kaldığı yerden devam eder.
    /// </summary>
    public async Task PlayerLeftAsync(string code)
    {
        var state = await games.GetStateAsync(code);
        if (state?.Phase == GamePhase.Question && await AllConnectedAnsweredAsync(code, state.QuestionIndex))
        {
            await EndQuestionAsync(code, state.QuestionIndex);
        }
    }

    /// <summary>Odaya (yeniden) bağlanan için oyunun o anki aşaması; lobideyse <c>null</c>.</summary>
    public async Task<GameSnapshot?> GetSnapshotAsync(string code, Guid? playerId)
    {
        var state = await games.GetStateAsync(code);
        if (state is null || state.Phase == GamePhase.Lobby)
        {
            return null;
        }

        if (state.Phase == GamePhase.Question && await ResumeTimerAsync(code, state))
        {
            // Süresi API kapalıyken dolmuş: soru şimdi kapandı, güncel aşama yeniden okunur.
            state = (await games.GetStateAsync(code))!;
        }

        var index = state.QuestionIndex;
        var scores = await games.GetScoresAsync(code);
        var myScore = playerId is { } me ? scores.GetValueOrDefault(me) : 0;

        switch (state.Phase)
        {
            case GamePhase.Question or GamePhase.Reveal:
                var question = (await games.GetQuestionAsync(code, index))!;
                var view = new QuestionView(
                    index, state.QuestionCount, question.Category, question.Text, question.Choices,
                    state.StartedAt, state.EndsAt, clock.GetUtcNow());
                var answers = await games.GetAnswersAsync(code, index);
                int? myChoice = playerId is { } id && answers.TryGetValue(id, out var mine) ? mine.Choice : null;
                var reveal = state.Phase == GamePhase.Reveal ? await BuildRevealAsync(code, index, question) : null;
                return new GameSnapshot(state.Phase, view, [.. answers.Keys], myChoice, reveal, null, myScore);

            default:
                var isFinal = state.Phase == GamePhase.Podium;
                var scoreboard = await BuildScoreboardAsync(code, index, state.QuestionCount, isFinal);
                return new GameSnapshot(state.Phase, null, [], null, null, scoreboard, myScore);
        }
    }

    /// <summary>Host'un "Sonraki" düğmesi: o anki aşamadan bir sonrakine.</summary>
    public async Task NextAsync(string code)
    {
        var state = await games.GetStateAsync(code) ?? throw new HubException("Oda bulunamadı.");
        var index = state.QuestionIndex;

        switch (state.Phase)
        {
            case GamePhase.Lobby:
                throw new HubException("Önce oyunu başlat.");

            case GamePhase.Question:
                // Süreyi beklemeden cevabı göster (ör. biri telefonunu bıraktıysa).
                await EndQuestionAsync(code, index);
                break;

            case GamePhase.Reveal:
                var isFinal = index + 1 >= state.QuestionCount;
                if (await games.TransitionAsync(code, GamePhase.Reveal, index, isFinal ? GamePhase.Podium : GamePhase.Scoreboard))
                {
                    await Room(code).ScoreboardShown(await BuildScoreboardAsync(code, index, state.QuestionCount, isFinal));
                }

                break;

            case GamePhase.Scoreboard:
                var next = index + 1;
                var question = await games.GetQuestionAsync(code, next) ?? throw new HubException("Soru bulunamadı.");
                var startedAt = clock.GetUtcNow();
                var endsAt = startedAt + _questionDuration;
                if (await games.StartQuestionAsync(code, next, startedAt, endsAt))
                {
                    await AnnounceQuestionAsync(code, next, question, state.QuestionCount, startedAt, endsAt);
                }

                break;

            default:
                throw new HubException("Oyun bitti.");
        }
    }

    /// <summary>
    /// Podyumdan sonra "Tekrar oyna": aynı oyuncular lobiye döner, puanlar sıfırlanır. Paket verilirse yeni tur
    /// o paketle oynanır. Lobi yeniden açıldığı için arada yeni oyuncu da katılabilir; host "Başlat"a basınca başlar.
    /// </summary>
    public async Task PlayAgainAsync(string code, Guid? packId)
    {
        var state = await games.GetStateAsync(code) ?? throw new HubException("Oda bulunamadı.");
        if (state.Phase != GamePhase.Podium)
        {
            throw new HubException("Yeni tur ancak oyun bitince başlatılabilir.");
        }

        var nextPackId = packId ?? state.PackId;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuizzardDbContext>();
            var pack = await db.Packs
                .AsNoTracking()
                .Where(p => p.Id == nextPackId)
                .Select(p => new { p.Title, HasQuestions = p.Questions.Any() })
                .SingleOrDefaultAsync()
                ?? throw new HubException("Paket bulunamadı.");
            if (!pack.HasQuestions)
            {
                throw new HubException("Pakette soru yok.");
            }

            if (!await games.ResetToLobbyAsync(code, state.QuestionCount, nextPackId, pack.Title))
            {
                throw new HubException("Yeni tur ancak oyun bitince başlatılabilir.");
            }
        }

        if (await rooms.GetLobbyAsync(code) is { } lobby)
        {
            await Room(code).LobbyUpdated(lobby);
        }
    }

    /// <summary>
    /// Soruyu kapatıp cevabı gösterir. Zamanlayıcı, son cevap ve host aynı anda tetikleyebilir;
    /// koşullu geçiş sayesinde yalnızca biri işler, diğerleri <c>false</c> alır.
    /// </summary>
    public async Task<bool> EndQuestionAsync(string code, int index)
    {
        if (!await games.TransitionAsync(code, GamePhase.Question, index, GamePhase.Reveal))
        {
            return false;
        }

        CancelTimer(code);

        var question = (await games.GetQuestionAsync(code, index))!;
        await Room(code).QuestionRevealed(await BuildRevealAsync(code, index, question));
        return true;
    }

    /// <summary>
    /// Zamanlayıcı bellekte (ADR 0003, karar 6): API yeniden başlarsa açık sorunun zamanlayıcısı kaybolur.
    /// Biri (yeniden) bağlandığında onarılır: süre dolmuşsa soru kapanır (<c>true</c>), dolmamışsa kalan
    /// süreye yeni zamanlayıcı kurulur. Yeniden başlayan API'ye istemciler kendiliğinden bağlandığı için
    /// bu, kopukluktan sonra ilk bağlantıda olur.
    /// </summary>
    private async Task<bool> ResumeTimerAsync(string code, GameState state)
    {
        var remaining = state.EndsAt - clock.GetUtcNow();
        if (remaining <= TimeSpan.Zero)
        {
            await EndQuestionAsync(code, state.QuestionIndex);
            return true;
        }

        if (!_timers.ContainsKey(code))
        {
            ScheduleTimer(code, state.QuestionIndex, remaining);
        }

        return false;
    }

    private async Task<RevealView> BuildRevealAsync(string code, int index, StoredQuestion question)
    {
        var answers = await games.GetAnswersAsync(code, index);
        var scores = await games.GetScoresAsync(code);
        var players = (await rooms.GetLobbyAsync(code))?.Players ?? [];

        var distribution = new int[question.Choices.Count];
        foreach (var answer in answers.Values)
        {
            distribution[answer.Choice]++;
        }

        var results = players
            .Select(p => answers.TryGetValue(p.Id, out var a)
                ? new PlayerResult(p.Id, a.Choice, a.Choice == question.CorrectIndex, a.Points, scores.GetValueOrDefault(p.Id))
                : new PlayerResult(p.Id, null, false, 0, scores.GetValueOrDefault(p.Id)))
            .ToList();

        return new RevealView(index, question.CorrectIndex, distribution, results);
    }

    // Bağlı oyuncuların hepsi cevapladı mı? Telefonu kilitlenen biri yüzünden herkes 20 saniye beklemesin.
    private async Task<bool> AllConnectedAnsweredAsync(string code, int index)
    {
        var connected = await rooms.GetConnectedPlayersAsync(code);
        if (connected.Count == 0)
        {
            return false;
        }

        var answers = await games.GetAnswersAsync(code, index);
        return connected.All(answers.ContainsKey);
    }

    public void Dispose()
    {
        foreach (var timer in _timers.Values)
        {
            timer.Dispose();
        }
    }

    private async Task AnnounceQuestionAsync(
        string code, int index, StoredQuestion question, int total, DateTimeOffset startedAt, DateTimeOffset endsAt)
    {
        ScheduleTimer(code, index, endsAt - clock.GetUtcNow());
        await Room(code).QuestionStarted(new QuestionView(
            index, total, question.Category, question.Text, question.Choices, startedAt, endsAt, clock.GetUtcNow()));
    }

    private async Task<ScoreboardView> BuildScoreboardAsync(string code, int index, int total, bool isFinal)
    {
        var scores = await games.GetScoresAsync(code);
        var answers = await games.GetAnswersAsync(code, index);
        var players = (await rooms.GetLobbyAsync(code))?.Players ?? [];

        // Bu sorudan önceki puan = toplam − bu soruda kazanılan; "yükselenler" bununla bulunur.
        var rows = players
            .Select(p =>
            {
                var score = scores.GetValueOrDefault(p.Id);
                return (Player: p, Score: score, Before: score - (answers.TryGetValue(p.Id, out var a) ? a.Points : 0));
            })
            .ToList();

        // Lobi listesi katılım sırasında; puanı eşit olanlar bu sırayı korur ve aynı dereceyi alır (1, 1, 3).
        var standings = rows
            .OrderByDescending(x => x.Score)
            .Select(x => new Standing(
                x.Player.Id,
                x.Player.Nickname,
                x.Score,
                Rank: 1 + rows.Count(o => o.Score > x.Score),
                PreviousRank: 1 + rows.Count(o => o.Before > x.Before)))
            .ToList();

        return new ScoreboardView(index, total, isFinal, standings);
    }

    private async Task<List<StoredQuestion>> LoadQuestionsAsync(Guid packId)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuizzardDbContext>();
        var questions = await db.Questions
            .AsNoTracking()
            .Where(q => q.PackId == packId)
            .Select(q => new StoredQuestion(q.Id, q.Category, q.Text, q.Choices, q.CorrectIndex))
            .ToArrayAsync();

        if (questions.Length == 0)
        {
            throw new HubException("Pakette soru yok.");
        }

        Random.Shared.Shuffle(questions);
        return [.. questions.Take(GameRules.QuestionsPerGame)];
    }

    private void ScheduleTimer(string code, int index, TimeSpan dueTime)
    {
        // TimeProvider'ın zamanlayıcısı: testlerde FakeTimeProvider ile saat ileri sarılınca tetiklenir.
        var timer = clock.CreateTimer(_ => OnTimer(code, index), null, dueTime, Timeout.InfiniteTimeSpan);
        _timers.AddOrUpdate(code, timer, (_, previous) =>
        {
            previous.Dispose();
            return timer;
        });
    }

    private void CancelTimer(string code)
    {
        if (_timers.TryRemove(code, out var timer))
        {
            timer.Dispose();
        }
    }

    private void OnTimer(string code, int index) =>
        _ = Task.Run(async () =>
        {
            try
            {
                await EndQuestionAsync(code, index);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Room {Code}: question {Index} could not be closed when time ran out.", code, index);
            }
        });

    private IGameClient Room(string code) => hub.Clients.Group(GameHub.RoomGroup(code));
}
