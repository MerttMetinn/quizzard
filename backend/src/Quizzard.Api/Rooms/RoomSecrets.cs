using System.Security.Cryptography;
using System.Text;

namespace Quizzard.Api.Rooms;

/// <summary>Oda kodu ve token üretimi. Hepsi kriptografik rastgele üreticiyle (tahmin edilemez).</summary>
public static class RoomSecrets
{
    public const int CodeLength = 6;

    /// <summary>
    /// Kod alfabesi: büyük ekrandan okunup telefona yazılırken karışan karakterler yok
    /// (0/O, 1/I/L). 31 karakter, 6 hane: yaklaşık 887 milyon olası kod.
    /// </summary>
    public const string CodeAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    private const int TokenBytes = 32;

    public static string NewCode() => RandomNumberGenerator.GetString(CodeAlphabet, CodeLength);

    /// <summary>256 bit rastgele token, URL'de ve JSON'da sorunsuz taşınsın diye base64url.</summary>
    public static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(TokenBytes))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>
    /// Redis'e token'ın kendisi değil SHA-256 özeti yazılır. Token zaten yüksek entropili olduğu için
    /// tuz (salt) ya da yavaş hash gerekmez; parola değil, rastgele anahtar.
    /// </summary>
    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>Kullanıcının yazdığı kodu karşılaştırılabilir hâle getirir ("k7q2m4 " → "K7Q2M4").</summary>
    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
