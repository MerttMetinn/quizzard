using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Tests;

/// <summary>Veritabanı şemasının (migration) kendisini test eder: seed ve kısıtlar.</summary>
public sealed class QuizzardDbContextTests(QuizzardApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Migration_SeedsAllStarterQuestions()
    {
        await using var scope = factory.CreateDbScope(out var db);

        var ids = await db.Questions.Select(q => q.Id).ToListAsync(Ct);

        Assert.Equal(
            QuestionSeed.Questions.Select(q => q.Id).Order(),
            ids.Order());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public async Task Insert_WithCorrectIndexOutOfRange_IsRejectedByCheckConstraint(int correctIndex)
    {
        await using var scope = factory.CreateDbScope(out var db);
        db.Questions.Add(new Question
        {
            Id = Guid.NewGuid(),
            Category = "Test",
            Text = "Geçersiz soru",
            Choices = ["A", "B", "C", "D"],
            CorrectIndex = correctIndex,
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));

        Assert.Contains("ck_questions_correct_index_in_range", exception.InnerException?.Message, StringComparison.Ordinal);
    }
}
