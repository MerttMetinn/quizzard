namespace Quizzard.Api.Game;

/// <summary>Oyunun sabit kuralları ve puan hesabı.</summary>
public static class GameRules
{
    public static readonly TimeSpan QuestionDuration = TimeSpan.FromSeconds(20);

    /// <summary>Bir oyunda sorulan soru sayısı; paket daha kısaysa paketin tamamı.</summary>
    public const int QuestionsPerGame = 10;

    public const int BasePoints = 500;
    public const int MaxSpeedBonus = 500;

    /// <summary>
    /// Doğru cevap: taban puan + kalan süreyle orantılı hız bonusu (anında cevap 1000, son saniyede ~500).
    /// Yanlış ya da boş cevap 0. Süre sunucunun saatiyle ölçülür; istemcinin söylediği zamana güvenilmez.
    /// </summary>
    public static int Points(bool correct, TimeSpan elapsed, TimeSpan duration)
    {
        if (!correct)
        {
            return 0;
        }

        var remaining = Math.Clamp(1 - (elapsed / duration), 0, 1);
        return BasePoints + (int)Math.Round(MaxSpeedBonus * remaining, MidpointRounding.AwayFromZero);
    }
}
