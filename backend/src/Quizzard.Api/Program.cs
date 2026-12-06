using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Quizzard.Api.Data;
using Quizzard.Api.Questions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddQuizzardDatabase();
builder.Services.AddScoped<IQuestionBank, EfQuestionBank>();

// Health checks:
//  - /health/live  -> süreç ayakta mı? (hiçbir bağımlılığı kontrol etmez)
//  - /health/ready -> trafik almaya hazır mı? (DbContext üzerinden veritabanına bağlanmayı dener)
builder.Services.AddHealthChecks()
    .AddDbContextCheck<QuizzardDbContext>("postgres", tags: ["ready"]);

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

await app.RunAsync();

// WebApplicationFactory<Program> ile entegrasyon testi yazabilmek için.
public partial class Program;
