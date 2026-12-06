using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Tests;

/// <summary>
/// Entegrasyon testleri: API gerçekten bellekte ayağa kalkar, HTTP üzerinden çağrılır.
/// IClassFixture sayesinde factory tüm testler için bir kez oluşturulur.
/// </summary>
public sealed class QuestionEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public QuestionEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // xUnit v3: test iptal edilirse (timeout, Ctrl+C) bekleyen HTTP çağrıları da hemen iptal olur.
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LiveHealthCheck_ReturnsOk()
    {
        var response = await _client.GetAsync("/health/live", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetRandom_ReturnsQuestionWithoutAnswer()
    {
        var response = await _client.GetAsync("/api/questions/random", Ct);

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("correctIndex", json, StringComparison.OrdinalIgnoreCase);

        var question = await response.Content.ReadFromJsonAsync<QuestionResponse>(Ct);
        Assert.NotNull(question);
        Assert.False(string.IsNullOrWhiteSpace(question.Text));
        Assert.Equal(4, question.Choices.Count);
    }

    [Fact]
    public async Task Answer_WithCorrectChoice_ReturnsCorrectTrue()
    {
        var question = GetAnyQuestionFromBank();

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
        var question = GetAnyQuestionFromBank();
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
        var question = GetAnyQuestionFromBank();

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

    private Question GetAnyQuestionFromBank() =>
        _factory.Services.GetRequiredService<IQuestionBank>().GetRandom();
}
