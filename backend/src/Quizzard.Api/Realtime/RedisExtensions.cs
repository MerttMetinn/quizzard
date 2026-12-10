using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Quizzard.Api.Realtime;

/// <summary>
/// Redis bağlantısı: canlı oda durumu ve (ileride) SignalR backplane burada tutulur. Bkz. ADR 0003.
/// </summary>
public static class RedisExtensions
{
    public const string ConnectionStringName = "Redis";

    public static IServiceCollection AddQuizzardRedis(this IServiceCollection services)
    {
        // ConnectionMultiplexer pahalıdır ve thread-safe'tir: uygulama boyunca tek bir tane paylaşılır.
        // Bağlantı dizesi ilk kullanımda okunur; testler WebApplicationFactory üzerinden kendi adresini verebilir.
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var connectionString = sp.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"'ConnectionStrings:{ConnectionStringName}' ayarı bulunamadı.");

            var options = ConfigurationOptions.Parse(connectionString);
            // Redis açılışta erişilemezse uygulama çökmesin; arka planda yeniden bağlanmayı denesin.
            // Durumu /health/ready raporlar.
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        return services;
    }

    public static IHealthChecksBuilder AddRedisCheck(this IHealthChecksBuilder builder, string name, string[] tags) =>
        builder.AddCheck<RedisHealthCheck>(name, tags: tags);
}

/// <summary>Redis'e PING atar; cevap gelmezse veya bağlantı yoksa "Unhealthy".</summary>
internal sealed class RedisHealthCheck(IConnectionMultiplexer redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var latency = await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"PING {latency.TotalMilliseconds:F0} ms");
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("Redis'e ulaşılamıyor.", ex);
        }
    }
}
