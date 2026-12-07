using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Quizzard.Api.Packs;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Tests;

/// <summary>
/// /api/packs entegrasyon testleri. Testler veritabanını paylaştığı için her test kendi paketini
/// oluşturur ve yalnızca onu kontrol eder; seed paketini değiştirmez.
/// </summary>
public sealed class PackEndpointsTests(QuizzardApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_IncludesSeededMixedPackWithQuestionCount()
    {
        var packs = await _client.GetFromJsonAsync<List<PackSummaryResponse>>("/api/packs", Ct);

        var mixed = Assert.Single(packs!, p => p.Id == QuestionSeed.MixedPackId);
        Assert.Equal(QuestionSeed.Questions.Count, mixed.QuestionCount);
    }

    [Fact]
    public async Task Get_ReturnsQuestionsInOrderWithAnswers()
    {
        var pack = await _client.GetFromJsonAsync<PackDetailResponse>($"/api/packs/{QuestionSeed.MixedPackId}", Ct);

        Assert.NotNull(pack);
        Assert.Equal(QuestionSeed.Questions.Select(q => q.Id), pack.Questions.Select(q => q.Id));
        Assert.Equal(QuestionSeed.Questions[0].CorrectIndex, pack.Questions[0].CorrectIndex);
    }

    [Fact]
    public async Task Get_UnknownPack_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/packs/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidPack_ReturnsCreatedAndCanBeFetched()
    {
        var request = ValidRequest("  Doksanlar  ", "Tarkan'dan tamagotchiye");

        var response = await _client.PostAsJsonAsync("/api/packs", request, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<PackDetailResponse>(Ct);
        Assert.NotNull(created);
        Assert.Equal($"/api/packs/{created.Id}", response.Headers.Location?.ToString());
        Assert.Equal("Doksanlar", created.Title);

        var fetched = await _client.GetFromJsonAsync<PackDetailResponse>($"/api/packs/{created.Id}", Ct);
        Assert.NotNull(fetched);
        Assert.Equal(["Tamagotchi nedir?", "Hangisi bir 90'lar dizisi?"], fetched.Questions.Select(q => q.Text));
        Assert.Equal(PackEndpoints.DefaultCategory, fetched.Questions[1].Category);
    }

    [Fact]
    public async Task Update_ReplacesTitleAndQuestions()
    {
        var created = await CreatePackAsync();
        var update = new SavePackRequest("Yeni başlık", null,
            [new SaveQuestionRequest("Bilim", "Tek soru kaldı", ["Evet", "Hayır"], 1)]);

        var response = await _client.PutAsJsonAsync($"/api/packs/{created.Id}", update, Ct);

        response.EnsureSuccessStatusCode();
        var fetched = await _client.GetFromJsonAsync<PackDetailResponse>($"/api/packs/{created.Id}", Ct);
        Assert.NotNull(fetched);
        Assert.Equal("Yeni başlık", fetched.Title);
        Assert.Null(fetched.Description);
        var question = Assert.Single(fetched.Questions);
        Assert.Equal("Tek soru kaldı", question.Text);
    }

    [Fact]
    public async Task Update_UnknownPack_ReturnsNotFound()
    {
        var response = await _client.PutAsJsonAsync($"/api/packs/{Guid.NewGuid()}", ValidRequest(), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesPack()
    {
        var created = await CreatePackAsync();

        var response = await _client.DeleteAsync($"/api/packs/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var afterDelete = await _client.GetAsync($"/api/packs/{created.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownPack_ReturnsNotFound()
    {
        var response = await _client.DeleteAsync($"/api/packs/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public static TheoryData<string, SavePackRequest> InvalidRequests => new()
    {
        { "Title", new SavePackRequest("", null, [Question()]) },
        { "Questions", new SavePackRequest("Boş paket", null, []) },
        { "Choices", new SavePackRequest("Paket", null, [Question(choices: ["Tek şık"])]) },
        { "Choices", new SavePackRequest("Paket", null, [Question(choices: ["Aynı", "aynı"])]) },
        { "Choices", new SavePackRequest("Paket", null, [Question(choices: ["A", "  "])]) },
        { "CorrectIndex", new SavePackRequest("Paket", null, [Question(correctIndex: 2)]) },
        { "Text", new SavePackRequest("Paket", null, [Question(text: "")]) },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Create_InvalidRequest_ReturnsValidationProblemForField(string field, SavePackRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/packs", request, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Contains(problem.Errors.Keys, key => key.EndsWith(field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Create_MalformedJson_ReturnsBadRequest()
    {
        using var content = new StringContent("{title: bozuk", System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/packs", content, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Play_ReturnsEveryQuestionOnceWithoutAnswers()
    {
        var pack = await CreatePackAsync(BigRequest(questionCount: 12));

        var response = await _client.GetAsync($"/api/packs/{pack.Id}/play", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("correctIndex", json, StringComparison.OrdinalIgnoreCase);

        var play = await response.Content.ReadFromJsonAsync<PackPlayResponse>(Ct);
        Assert.NotNull(play);
        Assert.Equal(pack.Title, play.Title);
        Assert.Equal(pack.Questions.Select(q => q.Id).Order(), play.Questions.Select(q => q.Id).Order());
    }

    [Fact]
    public async Task Play_ShufflesQuestionOrderBetweenRounds()
    {
        var pack = await CreatePackAsync(BigRequest(questionCount: 12));

        // 12 sorunun 5 turda hep aynı sırada gelme olasılığı (1/12!)^4: pratikte sıfır.
        var orders = new HashSet<string>();
        for (var round = 0; round < 5; round++)
        {
            var play = await _client.GetFromJsonAsync<PackPlayResponse>($"/api/packs/{pack.Id}/play", Ct);
            orders.Add(string.Join(',', play!.Questions.Select(q => q.Id)));
        }

        Assert.True(orders.Count > 1, "Sorular her turda aynı sırayla geldi.");
    }

    [Fact]
    public async Task Play_UnknownPack_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/packs/{Guid.NewGuid()}/play", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static SavePackRequest BigRequest(int questionCount) =>
        new("Büyük paket", null,
        [
            .. Enumerable.Range(1, questionCount)
                .Select(i => new SaveQuestionRequest(null, $"Soru {i}?", ["Evet", "Hayır"], i % 2)),
        ]);

    private async Task<PackDetailResponse> CreatePackAsync(SavePackRequest? request = null)
    {
        var response = await _client.PostAsJsonAsync("/api/packs", request ?? ValidRequest(), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PackDetailResponse>(Ct))!;
    }

    private static SavePackRequest ValidRequest(string title = "Test paketi", string? description = null) =>
        new(title, description,
        [
            new SaveQuestionRequest("Nostalji", "Tamagotchi nedir?", ["Sanal evcil hayvan", "Bir tatlı"], 0),
            new SaveQuestionRequest(null, "Hangisi bir 90'lar dizisi?", ["Bizimkiler", "Ezel", "Leyla ile Mecnun"], 0),
        ]);

    private static SaveQuestionRequest Question(
        string text = "Soru?", List<string>? choices = null, int correctIndex = 0) =>
        new(null, text, choices ?? ["A", "B"], correctIndex);
}
