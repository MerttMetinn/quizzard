using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Quizzard.Api.Game;
using Quizzard.Api.Packs;
using Quizzard.Api.Rooms;

namespace Quizzard.Api.Tests;

/// <summary>
/// Aynı API, ama saati testin elinde: <see cref="FakeTimeProvider"/> ileri sarılınca soru süresi dolar,
/// zamanlayıcı tetiklenir ve hız bonusu kesin sayılarla doğrulanabilir. Postgres/Redis konteynerleri
/// ana test sunucusuyla paylaşılır.
/// </summary>
public sealed class FakeClockApi : IAsyncDisposable
{
    private readonly QuizzardApiFactory _factory;

    public FakeClockApi(QuizzardApiFactory factory)
    {
        _factory = factory;
        App = NewInstance();
    }

    /// <summary>Aynı saat ve aynı Redis/Postgres ile ayrı bir API süreci (ör. yeniden başlatmayı taklit için).</summary>
    public WebApplicationFactory<Program> NewInstance() =>
        _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock)));

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 19, 20, 0, 0, TimeSpan.Zero));

    public WebApplicationFactory<Program> App { get; }

    public ValueTask DisposeAsync() => App.DisposeAsync();
}

/// <summary>Oyunun durum makinesi, zamanlayıcısı ve puanlaması (hub üzerinden, uçtan uca).</summary>
public sealed class GameFlowTests(FakeClockApi api) : IClassFixture<FakeClockApi>, IAsyncDisposable
{
    private static readonly SaveQuestionRequest Math = new("Matematik", "Bir artı bir kaç eder?", ["1", "2", "3"], 1);
    private static readonly SaveQuestionRequest Sky = new("Doğa", "Açık havada gökyüzü ne renktir?", ["Mavi", "Yeşil"], 0);

    private readonly HubTestKit _kit = new(api.App);

    private FakeTimeProvider Clock => api.Clock;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FullGame_ScoresBySpeed_ClosesOnTimer_AndEndsOnPodium()
    {
        var game = await StartRoomAsync([Math, Sky], "Ayşe", "Can");

        var firstQuestion = HubTestKit.NextEvent<QuestionView>(game.Players[0], nameof(IGameClient.QuestionStarted));
        await game.Host.InvokeAsync("StartGame", Ct);
        var q0 = await firstQuestion;
        Assert.Equal(0, q0.Index);
        Assert.Equal(2, q0.Total);
        Assert.Equal(GameRules.QuestionDuration, q0.EndsAt - q0.StartedAt);
        Assert.Equal(Clock.GetUtcNow(), q0.ServerTime);

        // Ayşe 5. saniyede doğru: 500 + 500 × (15/20) = 875.
        Clock.Advance(TimeSpan.FromSeconds(5));
        var progress = HubTestKit.NextEvent<AnswerProgress>(game.Host, nameof(IGameClient.AnswerProgress));
        await game.Players[0].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);
        Assert.Equal(new AnswerProgress(0, game.PlayerIds[0], 1, 2), await progress);

        // Can 10. saniyede yanlış; herkes cevapladığı için süre beklenmeden cevap gösterilir.
        Clock.Advance(TimeSpan.FromSeconds(5));
        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Players[1].InvokeAsync("SubmitAnswer", 0, WrongIndex(q0), Ct);
        var r0 = await reveal;
        Assert.Equal(CorrectIndex(q0), r0.CorrectIndex);
        Assert.Equal(1, r0.Distribution[CorrectIndex(q0)]);
        Assert.Equal(1, r0.Distribution[WrongIndex(q0)]);
        Assert.Equal(new PlayerResult(game.PlayerIds[0], CorrectIndex(q0), true, 875, 875), Result(r0, game.PlayerIds[0]));
        Assert.Equal(new PlayerResult(game.PlayerIds[1], WrongIndex(q0), false, 0, 0), Result(r0, game.PlayerIds[1]));

        var board = HubTestKit.NextEvent<ScoreboardView>(game.Host, nameof(IGameClient.ScoreboardShown));
        await game.Host.InvokeAsync("NextStep", Ct);
        var b0 = await board;
        Assert.False(b0.IsFinal);
        Assert.Equal(
            [("Ayşe", 875, 1, 1), ("Can", 0, 2, 1)],
            b0.Standings.Select(s => (s.Nickname, s.Score, s.Rank, s.PreviousRank)));

        var secondQuestion = HubTestKit.NextEvent<QuestionView>(game.Players[1], nameof(IGameClient.QuestionStarted));
        await game.Host.InvokeAsync("NextStep", Ct);
        var q1 = await secondQuestion;
        Assert.Equal(1, q1.Index);
        Assert.NotEqual(q0.Text, q1.Text);

        // Kimse cevaplamaz: süre dolunca sunucunun zamanlayıcısı soruyu kapatır.
        var timedOut = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        Clock.Advance(GameRules.QuestionDuration);
        Assert.All((await timedOut).Results, r => Assert.Null(r.Choice));

        var late = await Assert.ThrowsAsync<HubException>(
            () => game.Players[0].InvokeAsync("SubmitAnswer", 1, CorrectIndex(q1), Ct));
        Assert.Contains("kabul edilmiyor", late.Message);

        var podium = HubTestKit.NextEvent<ScoreboardView>(game.Host, nameof(IGameClient.ScoreboardShown));
        await game.Host.InvokeAsync("NextStep", Ct);
        Assert.True((await podium).IsFinal);

        var over = await Assert.ThrowsAsync<HubException>(() => game.Host.InvokeAsync("NextStep", Ct));
        Assert.Contains("Oyun bitti", over.Message);
    }

    [Fact]
    public async Task Answers_AreOnePerPlayer_ForTheCurrentQuestion_WithAValidChoice()
    {
        var game = await StartRoomAsync([Math, Sky], "Ece", "Mert");
        var started = HubTestKit.NextEvent<QuestionView>(game.Players[0], nameof(IGameClient.QuestionStarted));
        await game.Host.InvokeAsync("StartGame", Ct);
        var q0 = await started;

        await AssertRejectedAsync(game.Host, 0, 0, "yalnızca oyuncular");
        await AssertRejectedAsync(game.Players[0], 0, q0.Choices.Count, "Geçersiz şık");
        await AssertRejectedAsync(game.Players[0], 1, 0, "kabul edilmiyor");

        await game.Players[0].InvokeAsync("SubmitAnswer", 0, 0, Ct);
        await AssertRejectedAsync(game.Players[0], 0, 1, "zaten cevapladın");

        // Host süreyi beklemeden kapatabilir; cevap vermeyen oyuncu boş görünür.
        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Host.InvokeAsync("NextStep", Ct);
        Assert.Null(Result(await reveal, game.PlayerIds[1]).Choice);
    }

    [Fact]
    public async Task EqualScores_ShareTheSameRank()
    {
        var game = await StartRoomAsync([Math], "Selin", "Deniz");
        var started = HubTestKit.NextEvent<QuestionView>(game.Players[0], nameof(IGameClient.QuestionStarted));
        await game.Host.InvokeAsync("StartGame", Ct);
        var q0 = await started;

        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Players[0].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);
        await game.Players[1].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);
        await reveal;

        // Tek soruluk pakette cevaptan sonra doğrudan podyum gelir.
        var podium = HubTestKit.NextEvent<ScoreboardView>(game.Host, nameof(IGameClient.ScoreboardShown));
        await game.Host.InvokeAsync("NextStep", Ct);
        var final = await podium;
        Assert.True(final.IsFinal);
        Assert.All(final.Standings, s => Assert.Equal((1000, 1), (s.Score, s.Rank)));
    }

    [Fact]
    public async Task Scoreboard_RemembersPreviousRank_SoClimbersCanBeHighlighted()
    {
        var game = await StartRoomAsync([Math, Sky], "Ayşe", "Can");
        var q0 = await StartGameAsync(game);

        // 1. soru: yalnızca Ayşe, 5. saniyede doğru (875).
        Clock.Advance(TimeSpan.FromSeconds(5));
        await game.Players[0].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);
        await game.Players[1].InvokeAsync("SubmitAnswer", 0, WrongIndex(q0), Ct);
        await NextAsync<ScoreboardView>(game, nameof(IGameClient.ScoreboardShown));
        var q1 = await NextAsync<QuestionView>(game, nameof(IGameClient.QuestionStarted));

        // 2. soru: Can anında doğru (1000), Ayşe yanlış: Can 2.'likten 1.'liğe çıkar.
        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Players[1].InvokeAsync("SubmitAnswer", 1, CorrectIndex(q1), Ct);
        await game.Players[0].InvokeAsync("SubmitAnswer", 1, WrongIndex(q1), Ct);
        await reveal;
        var podium = await NextAsync<ScoreboardView>(game, nameof(IGameClient.ScoreboardShown));

        Assert.True(podium.IsFinal);
        Assert.Equal(
            [("Can", 1000, 1, 2), ("Ayşe", 875, 2, 1)],
            podium.Standings.Select(s => (s.Nickname, s.Score, s.Rank, s.PreviousRank)));
    }

    [Fact]
    public async Task PlayAgain_ReturnsSamePlayersToTheLobby_WithFreshScores_AndOptionallyANewPack()
    {
        var game = await StartRoomAsync([Math], "Ece", "Mert");
        var q0 = await StartGameAsync(game);

        var early = await Assert.ThrowsAsync<HubException>(() => game.Host.InvokeAsync("PlayAgain", (Guid?)null, Ct));
        Assert.Contains("oyun bitince", early.Message);

        await game.Players[0].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);
        await game.Players[1].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);
        await NextAsync<ScoreboardView>(game, nameof(IGameClient.ScoreboardShown));

        var notHost = await Assert.ThrowsAsync<HubException>(
            () => game.Players[0].InvokeAsync("PlayAgain", (Guid?)null, Ct));
        Assert.Contains("yalnızca oda sahibi", notHost.Message);

        var otherPack = await CreatePackAsync("İkinci tur", [Sky]);
        var backToLobby = HubTestKit.NextEvent<LobbyState>(game.Players[1], nameof(IGameClient.LobbyUpdated));
        await game.Host.InvokeAsync("PlayAgain", (Guid?)otherPack, Ct);
        var lobby = await backToLobby;
        Assert.Equal((GamePhase.Lobby, "İkinci tur"), (lobby.Phase, lobby.PackTitle));
        Assert.Equal(["Ece", "Mert"], lobby.Players.Select(p => p.Nickname).Order());

        // Yeni tur yeni paketin sorusuyla ve sıfır puanla başlar.
        var q = await StartGameAsync(game);
        Assert.Equal(Sky.Text, q.Text);
        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Host.InvokeAsync("NextStep", Ct);
        Assert.All((await reveal).Results, r => Assert.Equal(0, r.Score));
    }

    [Fact]
    public async Task Rejoining_MidGame_ReturnsTheCurrentPhase_WithOwnAnswerAndScore()
    {
        var game = await StartRoomAsync([Math, Sky], "Ayşe", "Can");
        var q0 = await StartGameAsync(game);
        Clock.Advance(TimeSpan.FromSeconds(5));
        await game.Players[0].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);

        // Sayfa yenilendi: aynı token'la yeni bağlantı.
        var again = await _kit.ConnectAsync();
        var snapshot = (await again.InvokeAsync<RoomSnapshot>("JoinRoom", game.Code, game.Tokens[0], Ct)).Game!;
        Assert.Equal(GamePhase.Question, snapshot.Phase);
        Assert.Equal((0, q0.Text, q0.EndsAt), (snapshot.Question!.Index, snapshot.Question.Text, snapshot.Question.EndsAt));
        Assert.Equal(Clock.GetUtcNow(), snapshot.Question.ServerTime);
        Assert.Equal(CorrectIndex(q0), snapshot.MyChoice);
        Assert.Equal(875, snapshot.MyScore);
        Assert.Equal([game.PlayerIds[0]], snapshot.AnsweredIds);

        // Host da yenileyince kimin cevapladığını görür; kendi cevabı/puanı yoktur.
        var host = await _kit.ConnectAsync();
        var hostSnapshot = (await host.InvokeAsync<RoomSnapshot>("JoinRoom", game.Code, game.HostToken, Ct)).Game!;
        Assert.Equal((null, 0), (hostSnapshot.MyChoice, hostSnapshot.MyScore));
        Assert.Equal([game.PlayerIds[0]], hostSnapshot.AnsweredIds);

        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Host.InvokeAsync("NextStep", Ct);
        await reveal;
        var late = await _kit.ConnectAsync();
        var revealSnapshot = (await late.InvokeAsync<RoomSnapshot>("JoinRoom", game.Code, game.Tokens[1], Ct)).Game!;
        Assert.Equal(CorrectIndex(q0), revealSnapshot.Reveal!.CorrectIndex);

        await NextAsync<ScoreboardView>(game, nameof(IGameClient.ScoreboardShown));
        var latest = await _kit.ConnectAsync();
        var boardSnapshot = (await latest.InvokeAsync<RoomSnapshot>("JoinRoom", game.Code, game.Tokens[0], Ct)).Game!;
        Assert.Equal((GamePhase.Scoreboard, 875), (boardSnapshot.Phase, boardSnapshot.MyScore));
        Assert.Equal("Ayşe", boardSnapshot.Scoreboard!.Standings[0].Nickname);
    }

    [Fact]
    public async Task DisconnectedPlayer_IsMarked_KeepsTheirScore_AndDoesNotHoldUpTheQuestion()
    {
        var game = await StartRoomAsync([Math, Sky], "Ece", "Mert");
        var q0 = await StartGameAsync(game);
        await game.Players[0].InvokeAsync("SubmitAnswer", 0, CorrectIndex(q0), Ct);

        // Mert'in telefonu kilitlendi: Ece zaten cevapladığı için soru süre dolmadan kapanır.
        var marked = HubTestKit.NextEvent<LobbyState>(
            game.Host, nameof(IGameClient.LobbyUpdated), l => l.Players.Any(p => !p.Connected));
        var reveal = HubTestKit.NextEvent<RevealView>(game.Host, nameof(IGameClient.QuestionRevealed));
        await game.Players[1].StopAsync(Ct);

        var lobby = await marked;
        Assert.False(lobby.Players.Single(p => p.Id == game.PlayerIds[1]).Connected);
        Assert.True(lobby.Players.Single(p => p.Id == game.PlayerIds[0]).Connected);
        Assert.Equal(0, (await reveal).Index);

        // Ece kopar ve döner: puanı yerinde, host ekranında yeniden bağlı.
        var back = HubTestKit.NextEvent<LobbyState>(
            game.Host, nameof(IGameClient.LobbyUpdated), l => l.Players.All(p => p.Id != game.PlayerIds[0] || p.Connected));
        await game.Players[0].StopAsync(Ct);
        var again = await _kit.ConnectAsync();
        var snapshot = (await again.InvokeAsync<RoomSnapshot>("JoinRoom", game.Code, game.Tokens[0], Ct)).Game!;
        Assert.Equal(1000, snapshot.MyScore);
        await back;
    }

    [Fact]
    public async Task AfterAnApiRestart_RejoiningRestoresTheQuestionTimer()
    {
        // 1. süreç: oyun başlar, sonra süreç "çöker" (zamanlayıcı bellekteydi, kaybolur).
        var before = api.NewInstance();
        await using var kitBefore = new HubTestKit(before);
        var pack = await CreatePackAsync("Yeniden başlatma", [Math, Sky]);
        var room = await kitBefore.CreateRoomAsync(pack);
        var host = await kitBefore.ConnectToRoomAsync(room.Code, room.HostToken);
        var player = await kitBefore.JoinRestAsync(room.Code, "Deniz");
        await kitBefore.ConnectToRoomAsync(room.Code, player.PlayerToken);
        var started = HubTestKit.NextEvent<QuestionView>(host, nameof(IGameClient.QuestionStarted));
        await host.InvokeAsync("StartGame", Ct);
        await started;
        Clock.Advance(TimeSpan.FromSeconds(5));
        await before.DisposeAsync();

        // 2. süreç: host kendiliğinden yeniden bağlanır; kalan 15 saniyeye zamanlayıcı yeniden kurulur.
        await using var after = api.NewInstance();
        await using var kitAfter = new HubTestKit(after);
        var hostAgain = await kitAfter.ConnectAsync();
        var snapshot = (await hostAgain.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, room.HostToken, Ct)).Game!;
        Assert.Equal(GamePhase.Question, snapshot.Phase);

        var reveal = HubTestKit.NextEvent<RevealView>(hostAgain, nameof(IGameClient.QuestionRevealed));
        Clock.Advance(TimeSpan.FromSeconds(15));
        Assert.Equal(0, (await reveal).Index);
    }

    [Fact]
    public async Task Rejoining_AfterTheQuestionTimeRanOutWhileTheApiWasDown_ClosesTheQuestion()
    {
        var before = api.NewInstance();
        await using var kitBefore = new HubTestKit(before);
        var pack = await CreatePackAsync("Süresi dolan", [Math]);
        var room = await kitBefore.CreateRoomAsync(pack);
        var host = await kitBefore.ConnectToRoomAsync(room.Code, room.HostToken);
        var player = await kitBefore.JoinRestAsync(room.Code, "Selin");
        await kitBefore.ConnectToRoomAsync(room.Code, player.PlayerToken);
        var started = HubTestKit.NextEvent<QuestionView>(host, nameof(IGameClient.QuestionStarted));
        await host.InvokeAsync("StartGame", Ct);
        await started;
        await before.DisposeAsync();
        Clock.Advance(GameRules.QuestionDuration + TimeSpan.FromSeconds(1));

        await using var after = api.NewInstance();
        await using var kitAfter = new HubTestKit(after);
        var playerAgain = await kitAfter.ConnectAsync();
        var snapshot = (await playerAgain.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, player.PlayerToken, Ct)).Game!;

        Assert.Equal(GamePhase.Reveal, snapshot.Phase);
        Assert.Null(snapshot.Reveal!.Results.Single().Choice);
    }

    [Fact]
    public async Task QuestionDuration_ComesFromConfiguration()
    {
        await using var app = api.NewInstance()
            .WithWebHostBuilder(builder => builder.UseSetting("Game:QuestionDuration", "00:00:05"));
        await using var kit = new HubTestKit(app);
        var pack = await CreatePackAsync("Kısa süre", [Math]);
        var room = await kit.CreateRoomAsync(pack);
        var host = await kit.ConnectToRoomAsync(room.Code, room.HostToken);
        var player = await kit.JoinRestAsync(room.Code, "Ece");
        await kit.ConnectToRoomAsync(room.Code, player.PlayerToken);

        var started = HubTestKit.NextEvent<QuestionView>(host, nameof(IGameClient.QuestionStarted));
        await host.InvokeAsync("StartGame", Ct);
        var question = await started;
        Assert.Equal(TimeSpan.FromSeconds(5), question.EndsAt - question.StartedAt);

        var reveal = HubTestKit.NextEvent<RevealView>(host, nameof(IGameClient.QuestionRevealed));
        Clock.Advance(TimeSpan.FromSeconds(5));
        Assert.Equal(0, (await reveal).Index);
    }

    public ValueTask DisposeAsync() => _kit.DisposeAsync();

    private async Task<QuestionView> StartGameAsync(Game game)
    {
        var started = HubTestKit.NextEvent<QuestionView>(game.Players[0], nameof(IGameClient.QuestionStarted));
        await game.Host.InvokeAsync("StartGame", Ct);
        return await started;
    }

    /// <summary>Host "Sonraki"ye basar ve beklenen olayı bekler.</summary>
    private static async Task<T> NextAsync<T>(Game game, string eventName)
    {
        var received = HubTestKit.NextEvent<T>(game.Host, eventName);
        await game.Host.InvokeAsync("NextStep", Ct);
        return await received;
    }

    private async Task<Guid> CreatePackAsync(string title, SaveQuestionRequest[] questions)
    {
        var pack = await _kit.Client.PostAsJsonAsync("/api/packs", new SavePackRequest(title, null, questions), Ct);
        pack.EnsureSuccessStatusCode();
        return (await pack.Content.ReadFromJsonAsync<PackDetailResponse>(Ct))!.Id;
    }

    private sealed record Game(
        string Code, string HostToken, HubConnection Host, List<HubConnection> Players, List<Guid> PlayerIds, List<string> Tokens);

    private async Task<Game> StartRoomAsync(SaveQuestionRequest[] questions, params string[] nicknames)
    {
        var packId = await CreatePackAsync("Oyun testi", questions);

        var room = await _kit.CreateRoomAsync(packId);
        var host = await _kit.ConnectToRoomAsync(room.Code, room.HostToken);
        var players = new List<HubConnection>();
        var ids = new List<Guid>();
        var tokens = new List<string>();
        foreach (var nickname in nicknames)
        {
            var player = await _kit.JoinRestAsync(room.Code, nickname);
            players.Add(await _kit.ConnectToRoomAsync(room.Code, player.PlayerToken));
            ids.Add(player.PlayerId);
            tokens.Add(player.PlayerToken);
        }

        return new Game(room.Code, room.HostToken, host, players, ids, tokens);
    }

    private static async Task AssertRejectedAsync(HubConnection connection, int questionIndex, int choice, string reason)
    {
        var error = await Assert.ThrowsAsync<HubException>(
            () => connection.InvokeAsync("SubmitAnswer", questionIndex, choice, Ct));
        Assert.Contains(reason, error.Message);
    }

    // Sorular karışık sırada gelir; doğru şıkkı metninden buluyoruz.
    private static int CorrectIndex(QuestionView question) =>
        question.Text == Math.Text ? Math.CorrectIndex : Sky.CorrectIndex;

    private static int WrongIndex(QuestionView question) => CorrectIndex(question) == 0 ? 1 : 0;

    private static PlayerResult Result(RevealView reveal, Guid playerId) =>
        Assert.Single(reveal.Results, r => r.PlayerId == playerId);
}
