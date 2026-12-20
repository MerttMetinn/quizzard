namespace Quizzard.Api.Game;

/// <summary>
/// Ortama göre değişebilen oyun ayarları (<c>Game</c> bölümü). Örneğin uçtan uca testler soru süresini
/// kısaltır: <c>Game__QuestionDuration=00:00:05</c>.
/// </summary>
public sealed class GameOptions
{
    public const string Section = "Game";

    public TimeSpan QuestionDuration { get; set; } = GameRules.QuestionDuration;
}
