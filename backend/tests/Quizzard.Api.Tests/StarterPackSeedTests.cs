using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Packs;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Tests;

public sealed class StarterPackSeedTests(QuizzardApiFactory factory)
{
    private const int MinStarterPacks = 4;
    private const int MinQuestionsPerPack = 10;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void StarterPacks_HaveEnoughPacksAndQuestionsWithUniqueIdsAndTitles()
    {
        var packs = StarterPackSeed.Packs;

        Assert.True(packs.Count >= MinStarterPacks, $"En az {MinStarterPacks} hazır paket olmalı.");
        Assert.All(packs, p => Assert.True(
            p.Questions.Count >= MinQuestionsPerPack, $"'{p.Title}' paketinde en az {MinQuestionsPerPack} soru olmalı."));
        Assert.Distinct(packs.Select(p => p.Id).Append(QuestionSeed.MixedPackId));
        Assert.Distinct(packs.Select(p => p.Title));
    }

    public static TheoryData<string> StarterPackTitles() => [.. StarterPackSeed.Packs.Select(p => p.Title)];

    // İçerik, kullanıcının API'ye göndereceği paketle aynı kurallardan geçmeli (SavePackRequest).
    [Theory]
    [MemberData(nameof(StarterPackTitles))]
    public void StarterPack_PassesSavePackValidation(string title)
    {
        var request = StarterPackSeed.Packs.Single(p => p.Title == title).ToRequest();

        var errors = Validate(request)
            .Concat(request.Questions.SelectMany((q, i) => Validate(q).Select(e => $"Soru {i + 1}: {e}")))
            .ToList();

        Assert.Empty(errors);
    }

    [Fact]
    public async Task List_IncludesEveryStarterPackWithItsQuestionCount()
    {
        var packs = await factory.CreateClient().GetFromJsonAsync<List<PackSummaryResponse>>("/api/packs", Ct);

        Assert.NotNull(packs);
        foreach (var starter in StarterPackSeed.Packs)
        {
            var pack = Assert.Single(packs, p => p.Id == starter.Id);
            Assert.Equal(starter.Title, pack.Title);
            Assert.Equal(starter.Questions.Count, pack.QuestionCount);
        }
    }

    [Fact]
    public async Task Seed_RunTwice_AddsNoDuplicatesAndLeavesOtherPacksAlone()
    {
        await using var db = factory.CreateIsolatedDbContext();
        try
        {
            await db.Database.MigrateAsync(Ct);
            var userPack = new QuestionPack
            {
                Id = Guid.CreateVersion7(),
                Title = "Bizim ekip",
                CreatedAt = DateTimeOffset.UtcNow,
            };
            db.Packs.Add(userPack);
            await db.SaveChangesAsync(Ct);

            await StarterPackSeed.SeedAsync(db, Ct);
            await StarterPackSeed.SeedAsync(db, Ct);

            var packs = await db.Packs.AsNoTracking().Include(p => p.Questions).ToListAsync(Ct);
            Assert.Equal(StarterPackSeed.Packs.Count + 1, packs.Count);
            Assert.Equal("Bizim ekip", Assert.Single(packs, p => p.Id == userPack.Id).Title);
            Assert.Equal(
                StarterPackSeed.Packs.Sum(p => p.Questions.Count),
                packs.Where(p => p.Id != userPack.Id).Sum(p => p.Questions.Count));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(Ct);
        }
    }

    private static IEnumerable<string> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results.Select(r => r.ErrorMessage ?? "?");
    }
}
