using Quizzard.Api.Game;

namespace Quizzard.Api.Tests;

/// <summary>Puan hesabının birim testleri: saf fonksiyon, sunucu ya da veritabanı gerekmez.</summary>
public sealed class GameRulesTests
{
    [Theory]
    [InlineData(0, 1000)]
    [InlineData(5, 875)]
    [InlineData(10, 750)]
    [InlineData(19.99, 500)]
    [InlineData(20, 500)]
    [InlineData(25, 500)]
    public void Points_CorrectAnswer_IsBasePlusBonusForRemainingTime(double elapsedSeconds, int expected)
    {
        var points = GameRules.Points(true, TimeSpan.FromSeconds(elapsedSeconds), TimeSpan.FromSeconds(20));

        Assert.Equal(expected, points);
    }

    [Fact]
    public void Points_WrongAnswer_IsZeroEvenWhenFast()
    {
        Assert.Equal(0, GameRules.Points(false, TimeSpan.Zero, TimeSpan.FromSeconds(20)));
    }
}
