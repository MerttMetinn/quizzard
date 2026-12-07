using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Quizzard.Api.Data;

namespace Quizzard.Api.Tests;

/// <summary>
/// Migration'ları gerçek veriye karşı test eder. Her test aynı Postgres konteynerinde kendi boş
/// veritabanını açar; böylece "eski şemada veri varken yeni migration'ı uygula" senaryosu denenebilir.
/// </summary>
public sealed class MigrationTests(QuizzardApiFactory factory)
{
    private const string MixedPackId = "8f1c2a4e-0000-4c1a-9d3e-000000000001";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddQuestionPacks_MovesExistingQuestionsIntoMixedPack()
    {
        await using var db = CreateIsolatedDbContext();
        try
        {
            // Paketlerden önceki şema: yalnızca ilk migration.
            await db.GetService<IMigrator>().MigrateAsync("InitialQuestions", Ct);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO questions (id, category, text, choices, correct_index)
                VALUES (gen_random_uuid(), 'Eski', 'Paketlerden önce eklenmiş soru 1', ARRAY['A','B'], 0),
                       (gen_random_uuid(), 'Eski', 'Paketlerden önce eklenmiş soru 2', ARRAY['A','B'], 1);
                """,
                Ct);

            await db.Database.MigrateAsync(Ct);

            var pack = await db.Packs.AsNoTracking().Include(p => p.Questions).SingleAsync(Ct);
            Assert.Equal(Guid.Parse(MixedPackId), pack.Id);
            Assert.Equal("Karışık", pack.Title);
            Assert.Equal(2, pack.Questions.Count);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(Ct);
        }
    }

    [Fact]
    public async Task AddQuestionPacks_OnEmptyDatabase_CreatesNoPack()
    {
        await using var db = CreateIsolatedDbContext();
        try
        {
            await db.Database.MigrateAsync(Ct);

            Assert.False(await db.Packs.AnyAsync(Ct));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(Ct);
        }
    }

    // Uygulamanın DbContext ayarlarının aynısı, ama seed kancaları olmadan ve ayrı bir veritabanına.
    private QuizzardDbContext CreateIsolatedDbContext()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(factory.ConnectionString)
        {
            Database = $"migration_test_{Guid.NewGuid():N}",
        }.ConnectionString;

        var options = new DbContextOptionsBuilder<QuizzardDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new QuizzardDbContext(options);
    }
}
