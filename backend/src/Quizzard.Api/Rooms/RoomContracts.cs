using System.ComponentModel.DataAnnotations;

namespace Quizzard.Api.Rooms;

/// <summary>Host'un seçtiği paketle oda açma isteği.</summary>
public sealed record CreateRoomRequest(Guid PackId);

/// <summary>
/// Açılan oda. <see cref="HostToken"/> yalnızca bu cevapta, bir kez görünür; sunucu onun yalnızca
/// hash'ini saklar. Host sonraki isteklerde (canlı lobi, oyunu başlatma) kendini bununla tanıtır.
/// </summary>
public sealed record CreateRoomResponse(string Code, string HostToken, Guid PackId, string PackTitle);

/// <summary>Kodla odaya katılma isteği: hesap yok, yalnızca takma ad.</summary>
public sealed record JoinRoomRequest(
    [property: Required(ErrorMessage = "Takma ad zorunlu.")]
    string Nickname) : IValidatableObject
{
    public const int NicknameMinLength = 2;
    public const int NicknameMaxLength = 16;

    // Uzunluk boşluklar kırpıldıktan sonra ölçülür: "  A  " geçerli bir takma ad değildir.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Nickname is null)
        {
            yield break;
        }

        var trimmed = Nickname.Trim();
        if (trimmed.Length is < NicknameMinLength or > NicknameMaxLength)
        {
            yield return new ValidationResult("Takma ad 2-16 karakter olmalı.", [nameof(Nickname)]);
        }
        else if (trimmed.Any(char.IsControl))
        {
            yield return new ValidationResult("Takma ad geçersiz karakter içeriyor.", [nameof(Nickname)]);
        }
    }
}

/// <summary>
/// Odaya katılan oyuncu. <see cref="PlayerToken"/> yalnızca bu cevapta görünür; telefon onu saklar ve
/// yeniden bağlanırken kendini bununla tanıtır.
/// </summary>
public sealed record JoinRoomResponse(Guid PlayerId, string PlayerToken, string Nickname, string RoomCode);

/// <summary>Lobinin anlık durumu; hub üzerinden host'a ve oyunculara gönderilir.</summary>
public sealed record LobbyState(
    string Code,
    string PackTitle,
    string Phase,
    int MaxPlayers,
    IReadOnlyList<LobbyPlayer> Players);

/// <summary>Odadaki bir oyuncu. <see cref="Connected"/>: şu an açık bir canlı bağlantısı var mı (yoksa ekranda soluk).</summary>
public sealed record LobbyPlayer(Guid Id, string Nickname, bool Connected);
