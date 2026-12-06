using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Quizzard.Api.Questions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IQuestionBank, InMemoryQuestionBank>();

// Health checks:
//  - /health/live  -> süreç ayakta mı? (hiçbir bağımlılığı kontrol etmez)
//  - /health/ready -> trafik almaya hazır mı? (veritabanı vb. kontrol edilir)
var healthChecks = builder.Services.AddHealthChecks();
var connectionString = builder.Configuration.GetConnectionString("Quizzard");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    healthChecks.AddNpgSql(connectionString, name: "postgres", tags: ["ready"]);
}

var app = builder.Build();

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

app.Run();

// WebApplicationFactory<Program> ile entegrasyon testi yazabilmek için.
public partial class Program;
