using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Data;

namespace Quizzard.Api.Rooms;

/// <summary>
/// Oda açma ve kodla katılma. Canlı lobi (kim katıldı, oyunu başlat) SignalR ile ayrı bir adımda gelir;
/// burada yalnızca odanın ve kimliklerin (token) oluşturulması var.
/// </summary>
public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/rooms").WithTags("Rooms");

        group.MapPost("/", Create).WithName("CreateRoom");
        group.MapPost("/{code}/players", Join).WithName("JoinRoom");

        return app;
    }

    internal static async Task<Results<Created<CreateRoomResponse>, ProblemHttpResult>> Create(
        CreateRoomRequest request,
        QuizzardDbContext db,
        RoomStore rooms,
        CancellationToken cancellationToken)
    {
        var pack = await db.Packs
            .AsNoTracking()
            .Where(p => p.Id == request.PackId)
            .Select(p => new { p.Id, p.Title })
            .FirstOrDefaultAsync(cancellationToken);

        if (pack is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Paket bulunamadı.",
                detail: "Oda açmak için var olan bir soru paketi seçin.");
        }

        var (code, hostToken) = await rooms.CreateAsync(pack.Id, pack.Title);
        // Odayı okuyan bir GET yok (lobi durumu hub'dan gelir); bu yüzden Location başlığı boş.
        return TypedResults.Created(
            default(string),
            new CreateRoomResponse(code, hostToken, pack.Id, pack.Title));
    }

    internal static async Task<Results<Created<JoinRoomResponse>, ProblemHttpResult>> Join(
        string code,
        JoinRoomRequest request,
        RoomStore rooms,
        IHubContext<GameHub, IGameClient> hub)
    {
        var roomCode = RoomSecrets.NormalizeCode(code);
        var nickname = request.Nickname.Trim();

        var result = await rooms.JoinAsync(roomCode, nickname);

        // Katılım REST ile oluyor; lobideki host ve oyuncular yeni kişiyi hub üzerinden anında görür.
        if (result.Status == JoinRoomStatus.Joined && await rooms.GetLobbyAsync(roomCode) is { } lobby)
        {
            await hub.Clients.Group(GameHub.RoomGroup(roomCode)).LobbyUpdated(lobby);
        }

        return result.Status switch
        {
            JoinRoomStatus.Joined => TypedResults.Created(
                default(string),
                new JoinRoomResponse(result.PlayerId, result.PlayerToken!, nickname, roomCode)),
            JoinRoomStatus.RoomNotFound => Problem(
                StatusCodes.Status404NotFound,
                "Oda bulunamadı.",
                "Kodu kontrol edin; oda kapanmış ya da süresi dolmuş olabilir."),
            JoinRoomStatus.GameStarted => Problem(
                StatusCodes.Status409Conflict,
                "Oyun başladı.",
                "Bu odada oyun başladığı için yeni oyuncu katılamaz."),
            JoinRoomStatus.RoomFull => Problem(
                StatusCodes.Status409Conflict,
                "Oda dolu.",
                $"Bir odada en fazla {RoomStore.MaxPlayers} oyuncu olabilir."),
            JoinRoomStatus.NicknameTaken => Problem(
                StatusCodes.Status409Conflict,
                "Takma ad alınmış.",
                "Bu odada aynı takma adla biri var; başka bir ad seçin."),
            _ => throw new InvalidOperationException($"Bilinmeyen katılım sonucu: {result.Status}"),
        };
    }

    private static ProblemHttpResult Problem(int status, string title, string detail) =>
        TypedResults.Problem(statusCode: status, title: title, detail: detail);
}
