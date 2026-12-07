using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Tests;

/// <summary>
/// Entegrasyon testleri: API bellekte ayağa kalkar, gerçek bir PostgreSQL'e (Testcontainers) bağlanır
/// ve HTTP üzerinden çağrılır.
/// </summary>
public sealed class QuestionEndpointsTests(QuizzardApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    // xUnit v3: test iptal edilirse (timeout, Ctrl+C) bekleyen HTTP çağrıları da hemen iptal olur.
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LiveHealthCheck_ReturnsOk()
    {
        var response = await _client.GetAsync("/health/live", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ReadyHealthCheck_WithDatabase_ReturnsOk()
    {
        var response = await _client.GetAsync("/health/ready", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetRandom_ReturnsSeededQuestionWithoutAnswer()
    {
        var response = await _client.GetAsync("/api/questions/random", Ct);

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("correctIndex", json, StringComparison.OrdinalIgnoreCase);

        var question = await response.Content.ReadFromJsonAsync<QuestionResponse>(Ct);
        Assert.NotNull(question);
        // Diğer testler paralel olarak kendi paketlerini ekleyebilir; soru seed'den gelmek zorunda değil,
        // ama veritabanında gerçekten var olmalı.
        await using var scope = factory.CreateDbScope(out var db);
        Assert.True(await db.Questions.AnyAsync(q => q.Id == question.Id, Ct));
    }

    [Fact]
    public async Task Answer_WithCorrectChoice_ReturnsCorrectTrue()
    {
        var question = await GetAnyQuestionAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/questions/{question.Id}/answer", new AnswerRequest(question.CorrectIndex), Ct);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AnswerResponse>(Ct);
        Assert.NotNull(result);
        Assert.True(result.Correct);
        Assert.Equal(question.CorrectIndex, result.CorrectIndex);
    }

    [Fact]
    public async Task Answer_WithWrongChoice_ReturnsCorrectFalse()
    {
        var question = await GetAnyQuestionAsync();
        var wrongIndex = (question.CorrectIndex + 1) % question.Choices.Count;

        var response = await _client.PostAsJsonAsync(
            $"/api/questions/{question.Id}/answer", new AnswerRequest(wrongIndex), Ct);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AnswerResponse>(Ct);
        Assert.NotNull(result);
        Assert.False(result.Correct);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(99)]
    public async Task Answer_WithOutOfRangeChoice_ReturnsBadRequest(int choiceIndex)
    {
        var question = await GetAnyQuestionAsync();

        var response = await _client.PostAsJsonAsync(
            $"/api/questions/{question.Id}/answer", new AnswerRequest(choiceIndex), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Answer_ForUnknownQuestion_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/questions/{Guid.NewGuid()}/answer", new AnswerRequest(0), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<Question> GetAnyQuestionAsync()
    {
        await using var scope = factory.CreateDbScope(out var db);
        return await db.Questions.AsNoTracking().FirstAsync(Ct);
    }
}
