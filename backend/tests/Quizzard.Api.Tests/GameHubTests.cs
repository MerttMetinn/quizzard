using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Quizzard.Api.Questions;
using Quizzard.Api.Rooms;

namespace Quizzard.Api.Tests;

/// <summary>
/// Canlı lobi (SignalR hub) testleri. Gerçek bir SignalR istemcisi test sunucusuna bağlanır;
/// test sunucusu WebSocket'i taşımadığı için long polling kullanılır (davranış aynı).
/// </summary>
public sealed class GameHubTests(QuizzardApiFactory factory) : IAsyncDisposable
{
    private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(10);

    private readonly HttpClient _client = factory.CreateClient();
    private readonly List<HubConnection> _connections = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Host_JoinRoom_ReturnsLobbyWithPackTitle()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();

        var lobby = await host.InvokeAsync<LobbyState>("JoinRoom", room.Code, room.HostToken, Ct);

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
            () => connection.InvokeAsync<LobbyState>("JoinRoom", room.Code, "yanlis-token", Ct));

        Assert.Contains("kimlik geçersiz", error.Message);
    }

    [Fact]
    public async Task Host_SeesPlayersJoinLive()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<LobbyState>("JoinRoom", room.Code, room.HostToken, Ct);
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

        var lobby = await connection.InvokeAsync<LobbyState>("JoinRoom", room.Code.ToLowerInvariant(), player.PlayerToken, Ct);

        Assert.Equal(player.PlayerId, Assert.Single(lobby.Players).Id);
    }

    [Theory]
    [InlineData("StartGame")]
    [InlineData("KickPlayer")]
    public async Task HostOnlyMethods_RejectPlayersAndAnonymousConnections(string method)
    {
        var room = await CreateRoomAsync();
        var player = await JoinRestAsync(room.Code, "Ece");
        var playerConnection = await ConnectAsync();
        await playerConnection.InvokeAsync<LobbyState>("JoinRoom", room.Code, player.PlayerToken, Ct);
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
        await host.InvokeAsync<LobbyState>("JoinRoom", room.Code, room.HostToken, Ct);
        var player = await JoinRestAsync(room.Code, "Deniz");
        var playerConnection = await ConnectAsync();
        await playerConnection.InvokeAsync<LobbyState>("JoinRoom", room.Code, player.PlayerToken, Ct);

        var kicked = NextEvent(playerConnection, nameof(IGameClient.Kicked));
        // Katılımın yayını (Deniz'li lobi) henüz yolda olabilir; çıkarmadan sonraki, boş lobiyi bekliyoruz.
        var update = NextEvent<LobbyState>(host, nameof(IGameClient.LobbyUpdated), l => l.Players.Count == 0);
        await host.InvokeAsync("KickPlayer", player.PlayerId, Ct);

        await kicked.WaitAsync(EventTimeout, Ct);
        Assert.Empty((await update.WaitAsync(EventTimeout, Ct)).Players);

        // Token artık hiçbir şey açmıyor; takma ad ise serbest kaldı.
        var retry = await ConnectAsync();
        await Assert.ThrowsAsync<HubException>(
            () => retry.InvokeAsync<LobbyState>("JoinRoom", room.Code, player.PlayerToken, Ct));
        Assert.Equal("Deniz", (await JoinRestAsync(room.Code, "Deniz")).Nickname);
    }

    [Fact]
    public async Task StartGame_WithoutPlayers_IsRejected()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<LobbyState>("JoinRoom", room.Code, room.HostToken, Ct);

        var error = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync("StartGame", Ct));

        Assert.Contains("en az bir oyuncu", error.Message);
    }

    [Fact]
    public async Task StartGame_NotifiesEveryoneAndClosesTheRoomToNewPlayers()
    {
        var room = await CreateRoomAsync();
        var host = await ConnectAsync();
        await host.InvokeAsync<LobbyState>("JoinRoom", room.Code, room.HostToken, Ct);
        var player = await JoinRestAsync(room.Code, "Mert");
        var playerConnection = await ConnectAsync();
        await playerConnection.InvokeAsync<LobbyState>("JoinRoom", room.Code, player.PlayerToken, Ct);

        var hostStarted = NextEvent(host, nameof(IGameClient.GameStarted));
        var playerStarted = NextEvent(playerConnection, nameof(IGameClient.GameStarted));
        await host.InvokeAsync("StartGame", Ct);

        await Task.WhenAll(hostStarted, playerStarted).WaitAsync(EventTimeout, Ct);
        var late = await _client.PostAsJsonAsync($"/api/rooms/{room.Code}/players", new JoinRoomRequest("Geç"), Ct);
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);

        var again = await Assert.ThrowsAsync<HubException>(() => host.InvokeAsync("StartGame", Ct));
        Assert.Contains("zaten başladı", again.Message);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var connection in _connections)
        {
            await connection.DisposeAsync();
        }
    }

    private async Task<HubConnection> ConnectAsync()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, GameHub.Path), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            })
            .Build();
        _connections.Add(connection);
        await connection.StartAsync(Ct);
        return connection;
    }

    /// <summary>
    /// Olayı beklemeye eylemden ÖNCE başlanmalı; yoksa erken gelen mesaj kaçabilir. <paramref name="match"/>
    /// verilirse ona uyan ilk mesaj beklenir: daha önceki bir eylemin yayını geç gelirse karışmasın.
    /// </summary>
    private static Task<T> NextEvent<T>(HubConnection connection, string name, Func<T, bool>? match = null)
    {
        var received = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? subscription = null;
        subscription = connection.On<T>(name, value =>
        {
            if (match is not null && !match(value))
            {
                return;
            }

            received.TrySetResult(value);
            subscription?.Dispose();
        });
        return received.Task;
    }

    private static Task NextEvent(HubConnection connection, string name)
    {
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On(name, () => received.TrySetResult());
        return received.Task;
    }

    private async Task<CreateRoomResponse> CreateRoomAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new CreateRoomRequest(QuestionSeed.MixedPackId), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateRoomResponse>(Ct))!;
    }

    private async Task<JoinRoomResponse> JoinRestAsync(string code, string nickname)
    {
        var response = await _client.PostAsJsonAsync($"/api/rooms/{code}/players", new JoinRoomRequest(nickname), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JoinRoomResponse>(Ct))!;
    }
}
