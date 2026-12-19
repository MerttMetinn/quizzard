using Microsoft.AspNetCore.SignalR;
using Quizzard.Api.Game;

namespace Quizzard.Api.Rooms;

/// <summary>Sunucunun istemcilere gönderdiği olaylar. Metot adı, istemcideki olay adıdır.</summary>
public interface IGameClient
{
    /// <summary>Lobide biri katıldı, çıkarıldı ya da aşama değişti: güncel durumun tamamı.</summary>
    Task LobbyUpdated(LobbyState lobby);

    /// <summary>Bu oyuncu host tarafından lobiden çıkarıldı; token'ı artık geçersiz.</summary>
    Task Kicked();

    /// <summary>Yeni soru başladı (doğru cevap olmadan).</summary>
    Task QuestionStarted(QuestionView question);

    /// <summary>Biri cevapladı: kaç kişinin cevapladığı.</summary>
    Task AnswerProgress(AnswerProgress progress);

    /// <summary>Soru kapandı: doğru şık, dağılım ve herkesin sonucu.</summary>
    Task QuestionRevealed(RevealView reveal);

    /// <summary>Ara skor tablosu ya da (son sorudan sonra) podyum.</summary>
    Task ScoreboardShown(ScoreboardView scoreboard);
}

/// <summary>
/// Odanın canlı kanalı. Bağlanan istemci önce <see cref="JoinRoom"/> ile oda kodunu ve REST'ten aldığı
/// token'ı gönderir; doğrulanınca odanın group'una eklenir ve kimliği bu bağlantı boyunca hatırlanır.
/// Kimliği doğrulanmamış bir bağlantı başka hiçbir metodu kullanamaz.
/// </summary>
public sealed class GameHub(RoomStore rooms, GameEngine game) : Hub<IGameClient>
{
    public const string Path = "/hubs/game";

    private const string IdentityKey = "identity";

    /// <summary>Odadaki herkes (host + oyuncular).</summary>
    public static string RoomGroup(string code) => $"room:{code}";

    /// <summary>Bir oyuncunun bağlantıları (aynı kişi iki sekmeden bağlı olabilir).</summary>
    public static string PlayerGroup(string code, Guid playerId) => $"room:{code}:player:{playerId}";

    /// <summary>
    /// Odaya katıl ya da (sayfa yenilenince, bağlantı kopup gelince) geri dön. Cevapta lobi ve oyun sürüyorsa
    /// oyunun o anki aşaması gelir; istemci kaldığı yerden devam eder.
    /// </summary>
    public async Task<RoomSnapshot> JoinRoom(string code, string token)
    {
        var roomCode = RoomSecrets.NormalizeCode(code);
        var identity = await rooms.AuthenticateAsync(roomCode, token)
            ?? throw new HubException("Oda bulunamadı ya da kimlik geçersiz.");

        // Aynı bağlantı ikinci kez katılırsa bağlantı sayacı iki kez artmasın.
        var firstJoin = !Context.Items.ContainsKey(IdentityKey);
        Context.Items[IdentityKey] = identity;
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(roomCode));
        if (identity.PlayerId is { } playerId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup(roomCode, playerId));
            if (firstJoin && await rooms.PlayerConnectedAsync(roomCode, playerId))
            {
                await BroadcastLobbyAsync(roomCode);
            }
        }

        var lobby = await rooms.GetLobbyAsync(roomCode)
            ?? throw new HubException("Oda bulunamadı ya da kimlik geçersiz.");
        return new RoomSnapshot(lobby, await game.GetSnapshotAsync(roomCode, identity.PlayerId));
    }

    /// <summary>
    /// Bağlantı kapandı (sekme kapandı, telefon kilitlendi, ağ gitti). Oyuncunun başka açık bağlantısı yoksa
    /// host ekranında soluk görünür; kaydı ve puanı durur, aynı token'la dönebilir.
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(IdentityKey, out var value)
            && value is RoomIdentity { PlayerId: { } playerId } player
            && await rooms.PlayerDisconnectedAsync(player.Code, playerId))
        {
            await BroadcastLobbyAsync(player.Code);
            await game.PlayerLeftAsync(player.Code);
        }

        await base.OnDisconnectedAsync(exception);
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

    public Task StartGame() => game.StartAsync(RequireHost().Code);

    /// <summary>Host, oyun bitince: aynı oyuncularla lobiye dön; <paramref name="packId"/> verilirse yeni paketle.</summary>
    public Task PlayAgain(Guid? packId) => game.PlayAgainAsync(RequireHost().Code, packId);

    /// <summary>Host: bir sonraki aşamaya geç (cevabı göster, skorlar, sonraki soru, podyum).</summary>
    public Task NextStep() => game.NextAsync(RequireHost().Code);

    /// <summary>
    /// Oyuncu: şu anki soruya cevap. Soru numarası, önceki sorunun geç kalan cevabı yeni soruya
    /// sayılmasın diye gönderilir. Her soruda tek hak; süre dışındaki cevap reddedilir.
    /// </summary>
    public Task SubmitAnswer(int questionIndex, int choiceIndex)
    {
        var player = RequirePlayer();
        return game.SubmitAnswerAsync(player.Code, player.PlayerId!.Value, questionIndex, choiceIndex);
    }

    private RoomIdentity RequirePlayer() =>
        Context.Items.TryGetValue(IdentityKey, out var value) && value is RoomIdentity { Role: RoomRole.Player } player
            ? player
            : throw new HubException("Bu işlemi yalnızca oyuncular yapabilir.");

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
