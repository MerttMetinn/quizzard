using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Packs;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Tests;

/// <summary>Veritabanı şemasının kendisini test eder: seed, ilişkiler ve kısıtlar.</summary>
public sealed class QuizzardDbContextTests(QuizzardApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seed_CreatesMixedPackWithAllStarterQuestions()
    {
        await using var scope = factory.CreateDbScope(out var db);

        var pack = await db.Packs
            .AsNoTracking()
            .Include(p => p.Questions)
            .SingleAsync(p => p.Id == QuestionSeed.MixedPackId, Ct);

        Assert.Equal(QuestionSeed.MixedPackTitle, pack.Title);
        Assert.Equal(
            QuestionSeed.Questions.Select(q => q.Id).Order(),
            pack.Questions.Select(q => q.Id).Order());
    }

    [Fact]
    public async Task DeletingPack_AlsoDeletesItsQuestions()
    {
        await using var scope = factory.CreateDbScope(out var db);
        // Testler aynı veritabanını paylaşıyor. Commit edilmeyen transaction sayesinde bu testin eklediği
        // veriyi paralel koşan diğer testler hiç görmez; dispose sırasında her şey geri alınır.
        await using var transaction = await db.Database.BeginTransactionAsync(Ct);
        var pack = new QuestionPack
        {
            Id = Guid.NewGuid(),
            Title = "Silinecek paket",
            CreatedAt = DateTimeOffset.UtcNow,
            Questions = [NewQuestion(), NewQuestion()],
        };
        db.Packs.Add(pack);
        await db.SaveChangesAsync(Ct);

        db.Packs.Remove(pack);
        await db.SaveChangesAsync(Ct);

        Assert.False(await db.Questions.AnyAsync(q => q.PackId == pack.Id, Ct));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public async Task Insert_WithCorrectIndexOutOfRange_IsRejectedByCheckConstraint(int correctIndex)
    {
        await using var scope = factory.CreateDbScope(out var db);
        var question = NewQuestion(QuestionSeed.MixedPackId, correctIndex);
        db.Questions.Add(question);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));

        Assert.Contains("ck_questions_correct_index_in_range", exception.InnerException?.Message, StringComparison.Ordinal);
    }

    private static Question NewQuestion(Guid packId = default, int correctIndex = 0) => new()
    {
        Id = Guid.NewGuid(),
        PackId = packId,
        Category = "Test",
        Text = "Test sorusu",
        Choices = ["A", "B", "C", "D"],
        CorrectIndex = correctIndex,
    };
}
