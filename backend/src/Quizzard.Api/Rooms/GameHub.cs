using Microsoft.AspNetCore.SignalR;

namespace Quizzard.Api.Rooms;

/// <summary>Sunucunun istemcilere gönderdiği olaylar. Metot adı, istemcideki olay adıdır.</summary>
public interface IGameClient
{
    /// <summary>Lobide biri katıldı, çıkarıldı ya da aşama değişti: güncel durumun tamamı.</summary>
    Task LobbyUpdated(LobbyState lobby);

    /// <summary>Bu oyuncu host tarafından lobiden çıkarıldı; token'ı artık geçersiz.</summary>
    Task Kicked();

    /// <summary>Host oyunu başlattı.</summary>
    Task GameStarted();
}

/// <summary>
/// Odanın canlı kanalı. Bağlanan istemci önce <see cref="JoinRoom"/> ile oda kodunu ve REST'ten aldığı
/// token'ı gönderir; doğrulanınca odanın group'una eklenir ve kimliği bu bağlantı boyunca hatırlanır.
/// Kimliği doğrulanmamış bir bağlantı başka hiçbir metodu kullanamaz.
/// </summary>
public sealed class GameHub(RoomStore rooms) : Hub<IGameClient>
{
    public const string Path = "/hubs/game";

    private const string IdentityKey = "identity";

    /// <summary>Odadaki herkes (host + oyuncular).</summary>
    public static string RoomGroup(string code) => $"room:{code}";

    /// <summary>Bir oyuncunun bağlantıları (aynı kişi iki sekmeden bağlı olabilir).</summary>
    public static string PlayerGroup(string code, Guid playerId) => $"room:{code}:player:{playerId}";

    public async Task<LobbyState> JoinRoom(string code, string token)
    {
        var roomCode = RoomSecrets.NormalizeCode(code);
        var identity = await rooms.AuthenticateAsync(roomCode, token)
            ?? throw new HubException("Oda bulunamadı ya da kimlik geçersiz.");

        Context.Items[IdentityKey] = identity;
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(roomCode));
        if (identity.PlayerId is { } playerId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup(roomCode, playerId));
        }

        return await rooms.GetLobbyAsync(roomCode)
            ?? throw new HubException("Oda bulunamadı ya da kimlik geçersiz.");
    }

    public async Task KickPlayer(Guid playerId)
    {
        var host = RequireHost();
        if (!await rooms.KickAsync(host.Code, playerId))
        {
            throw new HubException("Oyuncu lobide değil.");
        }

        await Clients.Group(PlayerGroup(host.Code, playerId)).Kicked();
        await BroadcastLobbyAsync(host.Code);
    }

    public async Task StartGame()
    {
        var host = RequireHost();
        var status = await rooms.StartAsync(host.Code);
        switch (status)
        {
            case StartGameStatus.Started:
                await Clients.Group(RoomGroup(host.Code)).GameStarted();
                await BroadcastLobbyAsync(host.Code);
                break;
            case StartGameStatus.NoPlayers:
                throw new HubException("Başlatmak için en az bir oyuncu gerekli.");
            case StartGameStatus.AlreadyStarted:
                throw new HubException("Oyun zaten başladı.");
            default:
                throw new HubException("Oda bulunamadı.");
        }
    }

    private RoomIdentity RequireHost() =>
        Context.Items.TryGetValue(IdentityKey, out var value) && value is RoomIdentity { Role: RoomRole.Host } host
            ? host
            : throw new HubException("Bu işlemi yalnızca oda sahibi yapabilir.");

    private async Task BroadcastLobbyAsync(string code)
    {
        if (await rooms.GetLobbyAsync(code) is { } lobby)
        {
            await Clients.Group(RoomGroup(code)).LobbyUpdated(lobby);
        }
    }
}
