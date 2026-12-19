using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Quizzard.Api.Game;
using Quizzard.Api.Questions;
using Quizzard.Api.Rooms;

namespace Quizzard.Api.Tests;

/// <summary>
/// Canlı lobi (SignalR hub) testleri. Gerçek bir SignalR istemcisi test sunucusuna bağlanır;
/// test sunucusu WebSocket'i taşımadığı için long polling kullanılır (davranış aynı).
/// </summary>
public sealed class GameHubTests(QuizzardApiFactory factory) : IAsyncDisposable
{
    private static readonly TimeSpan EventTimeout = HubTestKit.EventTimeout;

    private readonly HubTestKit _kit = new(factory);

    private HttpClient Client => _kit.Client;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Host_JoinRoom_ReturnsLobbyWithPackTitle()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();

        var lobby = (await host.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, room.HostToken, Ct)).Lobby;

        Assert.Equal(room.Code, lobby.Code);
        Assert.Equal(room.PackTitle, lobby.PackTitle);
        Assert.Equal(RoomStore.LobbyPhase, lobby.Phase);
        Assert.Empty(lobby.Players);
    }

    [Fact]
    public async Task JoinRoom_WithWrongToken_IsRejected()
    {
        var room = await CreateRoomAsync();
        var connection = await ConnectAsync();

        var error = await Assert.ThrowsAsync<HubException>(
            () => connection.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, "yanlis-token", Ct));

        Assert.Contains("kimlik geçersiz", error.Message);
    }

    [Fact]
    public async Task Host_SeesPlayersJoinLive()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, room.HostToken, Ct);
        var update = NextEvent<LobbyState>(host, nameof(IGameClient.LobbyUpdated));

        await JoinRestAsync(room.Code, "Ayşe");

        var lobby = await update.WaitAsync(EventTimeout, Ct);
        Assert.Equal("Ayşe", Assert.Single(lobby.Players).Nickname);
    }

    [Fact]
    public async Task Player_JoinRoom_WithPlayerToken_SeesThemselves()
    {
        var room = await CreateRoomAsync();
        var player = await JoinRestAsync(room.Code, "Can");
        var connection = await ConnectAsync();

        var lobby = (await connection.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code.ToLowerInvariant(), player.PlayerToken, Ct)).Lobby;

        var me = Assert.Single(lobby.Players);
        Assert.Equal((player.PlayerId, true), (me.Id, me.Connected));
    }

    [Theory]
    [InlineData("StartGame")]
    [InlineData("KickPlayer")]
    public async Task HostOnlyMethods_RejectPlayersAndAnonymousConnections(string method)
    {
        var room = await CreateRoomAsync();
        var player = await JoinRestAsync(room.Code, "Ece");
        var playerConnection = await ConnectAsync();
        await playerConnection.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, player.PlayerToken, Ct);
        var anonymous = await ConnectAsync();

        foreach (var connection in new[] { playerConnection, anonymous })
        {
            var error = await Assert.ThrowsAsync<HubException>(() => method == "StartGame"
                ? connection.InvokeAsync("StartGame", Ct)
                : connection.InvokeAsync("KickPlayer", player.PlayerId, Ct));
            Assert.Contains("yalnızca oda sahibi", error.Message);
        }
    }

    [Fact]
    public async Task Host_KicksPlayer_PlayerIsNotifiedAndTokenStopsWorking()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, room.HostToken, Ct);
        var player = await JoinRestAsync(room.Code, "Deniz");
        var playerConnection = await ConnectAsync();
        await playerConnection.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, player.PlayerToken, Ct);

        var kicked = NextEvent(playerConnection, nameof(IGameClient.Kicked));
        // Katılımın yayını (Deniz'li lobi) henüz yolda olabilir; çıkarmadan sonraki, boş lobiyi bekliyoruz.
        var update = NextEvent<LobbyState>(host, nameof(IGameClient.LobbyUpdated), l => l.Players.Count == 0);
        await host.InvokeAsync("KickPlayer", player.PlayerId, Ct);

        await kicked.WaitAsync(EventTimeout, Ct);
        Assert.Empty((await update.WaitAsync(EventTimeout, Ct)).Players);

        // Token artık hiçbir şey açmıyor; takma ad ise serbest kaldı.
        var retry = await ConnectAsync();
        await Assert.ThrowsAsync<HubException>(
            () => retry.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, player.PlayerToken, Ct));
        Assert.Equal("Deniz", (await JoinRestAsync(room.Code, "Deniz")).Nickname);
    }

    [Fact]
    public async Task StartGame_WithoutPlayers_IsRejected()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, room.HostToken, Ct);

        var error = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync("StartGame", Ct));

        Assert.Contains("en az bir oyuncu", error.Message);
    }

    [Fact]
    public async Task StartGame_SendsFirstQuestionToEveryoneAndClosesTheRoom()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, room.HostToken, Ct);
        var player = await JoinRestAsync(room.Code, "Mert");
        var playerConnection = await ConnectAsync();
        await playerConnection.InvokeAsync<RoomSnapshot>("JoinRoom", room.Code, player.PlayerToken, Ct);

        var hostStarted = NextEvent<QuestionView>(host, nameof(IGameClient.QuestionStarted));
        var playerStarted = NextEvent<QuestionView>(playerConnection, nameof(IGameClient.QuestionStarted));
        await host.InvokeAsync("StartGame", Ct);

        await Task.WhenAll(hostStarted, playerStarted).WaitAsync(EventTimeout, Ct);
        var late = await Client.PostAsJsonAsync($"/api/rooms/{room.Code}/players", new JoinRoomRequest("Geç"), Ct);
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);

        var again = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync("StartGame", Ct));
        Assert.Contains("zaten başladı", again.Message);
    }

    public ValueTask DisposeAsync() => _kit.DisposeAsync();

    private Task<HubConnection> ConnectAsync() => _kit.ConnectAsync();

    private static Task<T> NextEvent<T>(HubConnection connection, string name, Func<T, bool>? match = null) =>
        HubTestKit.NextEvent(connection, name, match);

    private static Task NextEvent(HubConnection connection, string name) => HubTestKit.NextEvent(connection, name);

    private Task<CreateRoomResponse> CreateRoomAsync() => _kit.CreateRoomAsync(QuestionSeed.MixedPackId);

    private Task<JoinRoomResponse> JoinRestAsync(string code, string nickname) => _kit.JoinRestAsync(code, nickname);
}
