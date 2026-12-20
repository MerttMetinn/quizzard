using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Quizzard.Api.Data;
using Quizzard.Api.Game;
using Quizzard.Api.Packs;
using Quizzard.Api.Questions;
using Quizzard.Api.Realtime;
using Quizzard.Api.Rooms;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
// İstek DTO'larındaki doğrulama kurallarını (DataAnnotations + IValidatableObject) her endpoint'te
// otomatik çalıştırır; hata varsa 400 + ProblemDetails döner.
builder.Services.AddValidation();
// Development'ta minimal API, okunamayan istekte (ör. bozuk JSON) istisna fırlatır; UseExceptionHandler
// bunu 500'e çevirirdi. Her ortamda 400 dönsün (gövdeyi UseStatusCodePages ProblemDetails olarak yazar).
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddQuizzardDatabase();
builder.Services.AddQuizzardRedis();
builder.Services.AddScoped<IQuestionBank, EfQuestionBank>();
builder.Services.AddSingleton<RoomStore>();
builder.Services.AddSingleton<GameStore>();
builder.Services.AddOptions<GameOptions>()
    .BindConfiguration(GameOptions.Section)
    .Validate(o => o.QuestionDuration > TimeSpan.Zero, "Game:QuestionDuration sıfırdan büyük olmalı.")
    .ValidateOnStart();
// Singleton: sorunun zamanlayıcıları uygulama boyunca yaşar.
builder.Services.AddSingleton<GameEngine>();
// SignalR + Redis backplane: backplane, uygulamanın zaten kullandığı Redis bağlantısını paylaşır.
builder.Services.AddSignalR().AddStackExchangeRedis();
builder.Services.AddOptions<RedisOptions>()
    .Configure<IConnectionMultiplexer>((options, redis) =>
    {
        options.Configuration.ChannelPrefix = RedisChannel.Literal("quizzard");
        options.ConnectionFactory = _ => Task.FromResult(redis);
    });

// Health checks:
//  - /health/live  -> süreç ayakta mı? (hiçbir bağımlılığı kontrol etmez)
//  - /health/ready -> trafik almaya hazır mı? (Postgres'e bağlanmayı ve Redis'e PING atmayı dener)
builder.Services.AddHealthChecks()
    .AddDbContextCheck<QuizzardDbContext>("postgres", tags: ["ready"])
    .AddRedisCheck("redis", tags: ["ready"]);

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.MigrateDatabaseAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    // OpenAPI dokümanı: http://localhost:5080/openapi/v1.json
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.MapQuestionEndpoints();
app.MapPackEndpoints();
app.MapRoomEndpoints();
app.MapHub<GameHub>(GameHub.Path);

await app.RunAsync();

// WebApplicationFactory<Program> ile entegrasyon testi yazabilmek için.
public partial class Program;
