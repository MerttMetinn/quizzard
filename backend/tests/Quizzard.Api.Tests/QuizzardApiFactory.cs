using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Quizzard.Api.Data;
using Quizzard.Api.Realtime;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

[assembly: AssemblyFixture(typeof(Quizzard.Api.Tests.QuizzardApiFactory))]

namespace Quizzard.Api.Tests;

/// <summary>
/// Testler için API + gerçek PostgreSQL ve Redis.
/// Testcontainers, test başlarken Docker'da geçici bir Postgres konteyneri açar, testler bitince siler.
/// AssemblyFixture sayesinde tüm test sınıfları aynı konteyneri ve aynı API örneğini paylaşır.
/// </summary>
public sealed class QuizzardApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // docker-compose.yml ile aynı imaj: testler üretimdekiyle aynı Postgres sürümüne karşı koşar.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19-alpine").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:8-alpine").Build();

    /// <summary>Testcontainers'taki Postgres'in bağlantı dizesi (ana test veritabanı).</summary>
    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        // Sunucuyu (ve dolayısıyla migration + seed'i) testler başlamadan, tek seferde oluşturuyoruz.
        // Aksi halde paralel koşan test sınıfları sunucuyu aynı anda ilk kez istediğinde
        // seed iki kez çalışıp "duplicate key" hatası verebiliyor.
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(
            $"ConnectionStrings:{DatabaseExtensions.ConnectionStringName}", _postgres.GetConnectionString());
        builder.UseSetting($"ConnectionStrings:{RedisExtensions.ConnectionStringName}", _redis.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }

    /// <summary>Veritabanına doğrudan erişmek isteyen testler için yeni bir scope + DbContext.</summary>
    public AsyncServiceScope CreateDbScope(out QuizzardDbContext db)
    {
        var scope = Services.CreateAsyncScope();
        db = scope.ServiceProvider.GetRequiredService<QuizzardDbContext>();
        return scope;
    }

    /// <summary>
    /// Aynı Postgres konteynerinde, testin kendine ait boş bir veritabanı. Uygulamanın DbContext ayarlarının
    /// aynısı, ama seed kancaları olmadan: migration ve seed'i test kendisi adım adım çalıştırır.
    /// Test bitince <c>EnsureDeletedAsync</c> ile silinmeli.
    /// </summary>
    public QuizzardDbContext CreateIsolatedDbContext()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Database = $"isolated_test_{Guid.NewGuid():N}",
        }.ConnectionString;

        var options = new DbContextOptionsBuilder<QuizzardDbContext>()
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new QuizzardDbContext(options);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }
}
