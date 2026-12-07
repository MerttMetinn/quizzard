using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Packs;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Data;

public static class DatabaseExtensions
{
    public const string ConnectionStringName = "Quizzard";

    public static IServiceCollection AddQuizzardDatabase(this IServiceCollection services)
    {
        // Bağlantı dizesi, DbContext ilk kez oluşturulurken okunur (uygulama başlarken değil).
        // Böylece testler WebApplicationFactory üzerinden kendi Testcontainers adresini verebilir.
        services.AddDbContext<QuizzardDbContext>((sp, options) =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"'ConnectionStrings:{ConnectionStringName}' ayarı bulunamadı.");

            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                // Migrate() sonrası EF Core bu metotları çağırır; seed verisi burada eklenir.
                // Sıra önemli: "Karışık" paketi yalnızca veritabanı tamamen boşken eklenir.
                .UseSeeding((context, _) =>
                {
                    QuestionSeed.Seed(context);
                    StarterPackSeed.Seed(context);
                })
                .UseAsyncSeeding(async (context, _, ct) =>
                {
                    await QuestionSeed.SeedAsync(context, ct);
                    await StarterPackSeed.SeedAsync(context, ct);
                });
        });

        return services;
    }

    /// <summary>
    /// Bekleyen migration'ları uygular (ve seed'i çalıştırır). Yalnızca geliştirme ortamı ve testler için:
    /// birden fazla instance aynı anda başlarsa yarışır. Üretimde migration ayrı bir deploy adımı olacak (Faz 6).
    /// </summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuizzardDbContext>();
        await db.Database.MigrateAsync();
    }
}
