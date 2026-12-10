using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Quizzard.Api.Realtime;
using StackExchange.Redis;

namespace Quizzard.Api.Tests;

public sealed class HealthCheckTests(QuizzardApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Live_ReturnsOk()
    {
        var response = await factory.CreateClient().GetAsync("/health/live", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ready_WithPostgresAndRedis_ReturnsOk()
    {
        var response = await factory.CreateClient().GetAsync("/health/ready", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ready_WhenRedisIsUnreachable_ReturnsServiceUnavailable()
    {
        // Kimsenin dinlemediği bir port; kısa zaman aşımıyla test hızlı biter.
        await using var withoutRedis = factory.WithWebHostBuilder(builder => builder.UseSetting(
            $"ConnectionStrings:{RedisExtensions.ConnectionStringName}",
            "127.0.0.1:1,connectTimeout=500,asyncTimeout=1000"));

        var response = await withoutRedis.CreateClient().GetAsync("/health/ready", Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Redis_IsReachableThroughSharedMultiplexer()
    {
        var redis = factory.Services.GetRequiredService<IConnectionMultiplexer>();
        var db = redis.GetDatabase();
        var key = $"test:{Guid.NewGuid():N}";

        await db.StringSetAsync(key, "büyü", TimeSpan.FromMinutes(1));

        Assert.Equal("büyü", (string?)await db.StringGetAsync(key));
    }
}
