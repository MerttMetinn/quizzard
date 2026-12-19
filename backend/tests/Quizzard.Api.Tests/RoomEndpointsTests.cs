using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Quizzard.Api.Questions;
using Quizzard.Api.Rooms;
using StackExchange.Redis;

namespace Quizzard.Api.Tests;

/// <summary>
/// /api/rooms entegrasyon testleri: gerçek Redis'e (Testcontainers) karşı. Her test kendi odasını açar.
/// </summary>
public sealed class RoomEndpointsTests(QuizzardApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private IDatabase Redis => factory.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_WithExistingPack_ReturnsReadableCodeAndHostToken()
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new CreateRoomRequest(QuestionSeed.MixedPackId), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var room = await response.Content.ReadFromJsonAsync<CreateRoomResponse>(Ct);
        Assert.NotNull(room);
        Assert.Equal(RoomSecrets.CodeLength, room.Code.Length);
        Assert.All(room.Code, c => Assert.Contains(c, RoomSecrets.CodeAlphabet));
        Assert.True(room.HostToken.Length >= 43, "Token en az 256 bit (base64url'de 43 karakter) olmalı.");
        Assert.Equal(QuestionSeed.MixedPackId, room.PackId);
    }

    [Fact]
    public async Task Create_StoresOnlyHostTokenHashWithIdleTtl()
    {
        var room = await CreateRoomAsync();

        var key = RoomStore.RoomKey(room.Code);
        var fields = (await Redis.HashGetAllAsync(key)).ToStringDictionary();
        Assert.Equal(RoomSecrets.Hash(room.HostToken), fields["hostTokenHash"]);
        Assert.DoesNotContain(room.HostToken, fields.Values);
        Assert.Equal(RoomStore.LobbyPhase, fields["phase"]);

        var ttl = await Redis.KeyTimeToLiveAsync(key);
        Assert.NotNull(ttl);
        Assert.InRange(ttl.Value, TimeSpan.FromMinutes(29), RoomStore.IdleTtl);
    }

    [Fact]
    public async Task Create_UnknownPack_ReturnsNotFoundProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new CreateRoomRequest(Guid.NewGuid()), Ct);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Paket bulunamadı.");
    }

    [Fact]
    public async Task Join_WithCodeAndNickname_ReturnsPlayerIdentity()
    {
        var room = await CreateRoomAsync();

        // Kod küçük harf ve boşlukla yazılsa da bulunur; takma ad kırpılır.
        var response = await JoinAsync($" {room.Code.ToLowerInvariant()} ", "  Ayşe  ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var player = await response.Content.ReadFromJsonAsync<JoinRoomResponse>(Ct);
        Assert.NotNull(player);
        Assert.NotEqual(Guid.Empty, player.PlayerId);
        Assert.Equal("Ayşe", player.Nickname);
        Assert.Equal(room.Code, player.RoomCode);

        var stored = (string?)await Redis.HashGetAsync(RoomStore.PlayersKey(room.Code), player.PlayerId.ToString());
        Assert.NotNull(stored);
        Assert.Contains(RoomSecrets.Hash(player.PlayerToken), stored);
        Assert.DoesNotContain(player.PlayerToken, stored);
        Assert.NotNull(await Redis.KeyTimeToLiveAsync(RoomStore.PlayersKey(room.Code)));
    }

    [Fact]
    public async Task Join_UnknownRoom_ReturnsNotFoundProblem()
    {
        var response = await JoinAsync("ZZZZZZ", "Ayşe");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Oda bulunamadı.");
    }

    [Theory]
    [InlineData("AYŞE")]
    [InlineData("ayşe")]
    public async Task Join_SameNicknameIgnoringCase_ReturnsConflict(string second)
    {
        var room = await CreateRoomAsync();
        (await JoinAsync(room.Code, "Ayşe")).EnsureSuccessStatusCode();

        var response = await JoinAsync(room.Code, second);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Takma ad alınmış.");
    }

    [Fact]
    public async Task Join_TurkishDotlessAndDottedI_AreDifferentNicknames()
    {
        var room = await CreateRoomAsync();
        (await JoinAsync(room.Code, "Işık")).EnsureSuccessStatusCode();

        // "ışık" Türkçe küçük harfle "Işık" ile aynı; "İşik" ise farklı bir ad.
        await AssertProblemAsync(await JoinAsync(room.Code, "ışık"), HttpStatusCode.Conflict, "Takma ad alınmış.");
        Assert.Equal(HttpStatusCode.Created, (await JoinAsync(room.Code, "İşik")).StatusCode);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("   ")]
    [InlineData("Çok uzun bir takma ad")]
    public async Task Join_InvalidNickname_ReturnsValidationProblem(string nickname)
    {
        var room = await CreateRoomAsync();

        var response = await JoinAsync(room.Code, nickname);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Contains(nameof(JoinRoomRequest.Nickname), problem.Errors.Keys);
    }

    [Fact]
    public async Task Join_FullRoom_ReturnsConflict()
    {
        var room = await CreateRoomAsync();
        for (var i = 1; i <= RoomStore.MaxPlayers; i++)
        {
            (await JoinAsync(room.Code, $"Oyuncu {i}")).EnsureSuccessStatusCode();
        }

        var response = await JoinAsync(room.Code, "Geç kalan");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Oda dolu.");
    }

    [Fact]
    public async Task Join_ConcurrentJoinsNeverExceedCapacity()
    {
        var room = await CreateRoomAsync();

        // Aynı anda kapasitenin iki katı kadar istek: Lua betiği atomik olduğu için tam MaxPlayers kişi girer.
        var responses = await Task.WhenAll(
            Enumerable.Range(1, RoomStore.MaxPlayers * 2).Select(i => JoinAsync(room.Code, $"Hızlı {i}")));

        Assert.Equal(RoomStore.MaxPlayers, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(RoomStore.MaxPlayers, await Redis.HashLengthAsync(RoomStore.PlayersKey(room.Code)));
    }

    [Fact]
    public async Task Join_AfterGameStarted_ReturnsConflict()
    {
        var room = await CreateRoomAsync();
        // Oyunu başlatan akış (SignalR) henüz yok; aşamayı doğrudan Redis'te değiştiriyoruz.
        await Redis.HashSetAsync(RoomStore.RoomKey(room.Code), "phase", "question");

        var response = await JoinAsync(room.Code, "Ayşe");

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Oyun başladı.");
    }

    private async Task<CreateRoomResponse> CreateRoomAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/rooms", new CreateRoomRequest(QuestionSeed.MixedPackId), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateRoomResponse>(Ct))!;
    }

    private Task<HttpResponseMessage> JoinAsync(string code, string nickname) =>
        _client.PostAsJsonAsync($"/api/rooms/{Uri.EscapeDataString(code)}/players", new JoinRoomRequest(nickname), Ct);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string title)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal(title, problem?.Title);
    }
}
