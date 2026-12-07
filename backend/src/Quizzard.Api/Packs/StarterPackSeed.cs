using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Quizzard.Api.Packs;

/// <summary>Hazır başlangıç paketlerinden biri, StarterPacks.json'daki hâliyle.</summary>
internal sealed record StarterPack(
    Guid Id,
    string Title,
    string? Description,
    IReadOnlyList<SaveQuestionRequest> Questions)
{
    /// <summary>Kullanıcının göndereceği istekle aynı doğrulama kurallarından geçebilsin diye.</summary>
    public SavePackRequest ToRequest() => new(Title, Description, Questions);
}

/// <summary>
/// Hazır paketleri (Genel Kültür, Yazılım &amp; İnternet, Türkiye, Bilim) ekler. İçerik koddan ayrı,
/// derlemeye gömülü StarterPacks.json dosyasındadır. Her paketin sabit bir kimliği vardır; seed yalnızca
/// veritabanında olmayan kimlikleri ekler: tekrar çalışınca kopya oluşturmaz, var olan paketlere dokunmaz.
/// </summary>
internal static class StarterPackSeed
{
    private const string ResourceName = "Quizzard.Api.StarterPacks.json";

    private static readonly Lazy<IReadOnlyList<StarterPack>> LazyPacks = new(Load);

    public static IReadOnlyList<StarterPack> Packs => LazyPacks.Value;

    public static void Seed(DbContext context)
    {
        var packs = context.Set<QuestionPack>();
        var ids = Packs.Select(p => p.Id).ToList();
        var existing = packs.Where(p => ids.Contains(p.Id)).Select(p => p.Id).ToHashSet();

        if (AddMissing(packs, existing))
        {
            context.SaveChanges();
        }
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var packs = context.Set<QuestionPack>();
        var ids = Packs.Select(p => p.Id).ToList();
        var existing = await packs.Where(p => ids.Contains(p.Id)).Select(p => p.Id)
            .ToHashSetAsync(cancellationToken);

        if (AddMissing(packs, existing))
        {
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static bool AddMissing(DbSet<QuestionPack> packs, HashSet<Guid> existing)
    {
        var added = false;
        foreach (var starter in Packs.Where(p => !existing.Contains(p.Id)))
        {
            var pack = new QuestionPack
            {
                Id = starter.Id,
                Title = starter.Title,
                Description = starter.Description,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            pack.Questions.AddRange(PackEndpoints.ToQuestions(pack.Id, starter.Questions));
            packs.Add(pack);
            added = true;
        }

        return added;
    }

    private static IReadOnlyList<StarterPack> Load()
    {
        using var stream = typeof(StarterPackSeed).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Gömülü kaynak bulunamadı: {ResourceName}");

        return JsonSerializer.Deserialize<List<StarterPack>>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException($"{ResourceName} boş.");
    }
}
