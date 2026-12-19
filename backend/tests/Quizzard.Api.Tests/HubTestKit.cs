using System.Net.Http.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Quizzard.Api.Game;
using Quizzard.Api.Rooms;

namespace Quizzard.Api.Tests;

/// <summary>
/// Hub testleri için ortak araçlar: test sunucusuna gerçek SignalR istemcisiyle bağlanma, oda açma,
/// REST ile katılma ve bir olayı bekleme. Test sunucusu WebSocket taşımadığı için long polling kullanılır.
/// </summary>
public sealed class HubTestKit(WebApplicationFactory<Program> app) : IAsyncDisposable
{
    public static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(10);

    private readonly List<HubConnection> _connections = [];

    public HttpClient Client { get; } = app.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async Task<HubConnection> ConnectAsync()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(app.Server.BaseAddress, GameHub.Path), options =>
            {
                options.Transports = HttpTransportType.LongPolling;
                options.HttpMessageHandlerFactory = _ => app.Server.CreateHandler();
            })
            .Build();
        _connections.Add(connection);
        await connection.StartAsync(Ct);
        return connection;
    }

    /// <summary>Bağlanır ve token'la odaya tanıtır.</summary>
    public async Task<HubConnection> ConnectToRoomAsync(string code, string token)
    {
        var connection = await ConnectAsync();
        await connection.InvokeAsync<RoomSnapshot>("JoinRoom", code, token, Ct);
        return connection;
    }

    public async Task<CreateRoomResponse> CreateRoomAsync(Guid packId)
    {
        var response = await Client.PostAsJsonAsync("/api/rooms", new CreateRoomRequest(packId), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateRoomResponse>(Ct))!;
    }

    public async Task<JoinRoomResponse> JoinRestAsync(string code, string nickname)
    {
        var response = await Client.PostAsJsonAsync($"/api/rooms/{code}/players", new JoinRoomRequest(nickname), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JoinRoomResponse>(Ct))!;
    }

    /// <summary>
    /// Olayı beklemeye eylemden ÖNCE başlanmalı; yoksa erken gelen mesaj kaçabilir. <paramref name="match"/>
    /// verilirse ona uyan ilk mesaj beklenir: daha önceki bir eylemin yayını geç gelirse karışmasın.
    /// </summary>
    public static Task<T> NextEvent<T>(HubConnection connection, string name, Func<T, bool>? match = null)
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
        return received.Task.WaitAsync(EventTimeout, Ct);
    }

    public static Task NextEvent(HubConnection connection, string name)
    {
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On(name, () => received.TrySetResult());
        return received.Task.WaitAsync(EventTimeout, Ct);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var connection in _connections)
        {
            await connection.DisposeAsync();
        }

        Client.Dispose();
    }
}
