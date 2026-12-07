using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Data;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Packs;

/// <summary>
/// Soru paketi CRUD'u. Doğrulama, istek DTO'larındaki kurallarla .NET 10'un yerleşik minimal API
/// doğrulaması tarafından yapılır (Program.cs: AddValidation); hatalı istek handler'a hiç ulaşmaz.
/// Not: hesaplar M4'te gelene kadar herkes her paketi düzenleyebilir (bilinçli, geçici).
/// </summary>
public static class PackEndpoints
{
    public const string DefaultCategory = "Genel";

    public static IEndpointRouteBuilder MapPackEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/packs").WithTags("Packs");

        group.MapGet("/", List).WithName("ListPacks");
        group.MapGet("/{id:guid}", Get).WithName("GetPack");
        group.MapGet("/{id:guid}/play", Play).WithName("PlayPack");
        group.MapPost("/", Create).WithName("CreatePack");
        group.MapPut("/{id:guid}", Update).WithName("UpdatePack");
        group.MapDelete("/{id:guid}", Delete).WithName("DeletePack");

        return app;
    }

    internal static async Task<Ok<List<PackSummaryResponse>>> List(
        QuizzardDbContext db,
        CancellationToken cancellationToken)
    {
        var packs = await db.Packs
            .AsNoTracking()
            .OrderBy(p => p.Title)
            .Select(p => new PackSummaryResponse(p.Id, p.Title, p.Description, p.Questions.Count, p.CreatedAt))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(packs);
    }

    internal static async Task<Results<Ok<PackDetailResponse>, NotFound>> Get(
        Guid id,
        QuizzardDbContext db,
        CancellationToken cancellationToken)
    {
        var pack = await FindWithQuestionsAsync(db, id, asNoTracking: true, cancellationToken);
        return pack is null ? TypedResults.NotFound() : TypedResults.Ok(ToDetail(pack));
    }

    /// <summary>
    /// Tek kişilik oyun için paketin soruları, her çağrıda yeniden karıştırılmış sırayla ve doğru cevap
    /// olmadan. Bir tur bu listeyi baştan sona oynar: aynı soru tur içinde iki kez gelmez.
    /// Cevap kontrolü /api/questions/{id}/answer ile yapılır.
    /// </summary>
    internal static async Task<Results<Ok<PackPlayResponse>, NotFound>> Play(
        Guid id,
        QuizzardDbContext db,
        CancellationToken cancellationToken)
    {
        var pack = await FindWithQuestionsAsync(db, id, asNoTracking: true, cancellationToken);
        if (pack is null)
        {
            return TypedResults.NotFound();
        }

        var questions = pack.Questions
            .Select(q => new QuestionResponse(q.Id, q.Category, q.Text, q.Choices))
            .ToArray();
        Random.Shared.Shuffle(questions);

        return TypedResults.Ok(new PackPlayResponse(pack.Id, pack.Title, questions));
    }

    internal static async Task<Created<PackDetailResponse>> Create(
        SavePackRequest request,
        QuizzardDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var pack = new QuestionPack
        {
            Id = Guid.CreateVersion7(),
            Title = request.Title.Trim(),
            Description = NormalizeDescription(request.Description),
            CreatedAt = clock.GetUtcNow(),
        };
        pack.Questions.AddRange(ToQuestions(pack.Id, request.Questions));

        db.Packs.Add(pack);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/packs/{pack.Id}", ToDetail(pack));
    }

    internal static async Task<Results<Ok<PackDetailResponse>, NotFound>> Update(
        Guid id,
        SavePackRequest request,
        QuizzardDbContext db,
        CancellationToken cancellationToken)
    {
        var pack = await FindWithQuestionsAsync(db, id, asNoTracking: false, cancellationToken);
        if (pack is null)
        {
            return TypedResults.NotFound();
        }

        pack.Title = request.Title.Trim();
        pack.Description = NormalizeDescription(request.Description);

        // Soru listesi bütünüyle değişir: listeden çıkarılan sorular, zorunlu ilişki olduğu için
        // EF tarafından silinir ("orphan" silme); yeniler eklenir.
        pack.Questions.Clear();
        var newQuestions = ToQuestions(pack.Id, request.Questions).ToList();
        // Yeni sorulara Id'yi kendimiz verdiğimiz için, yalnızca koleksiyona eklesek EF onları
        // "var olan kayıt" sanıp UPDATE gönderirdi. DbSet'e eklemek durumlarını açıkça Added yapar.
        db.Questions.AddRange(newQuestions);
        pack.Questions.AddRange(newQuestions);

        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Ok(ToDetail(pack));
    }

    internal static async Task<Results<NoContent, NotFound>> Delete(
        Guid id,
        QuizzardDbContext db,
        CancellationToken cancellationToken)
    {
        // Paketi belleğe yüklemeden tek bir DELETE sorgusu; sorular cascade ile silinir.
        var deleted = await db.Packs.Where(p => p.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static Task<QuestionPack?> FindWithQuestionsAsync(
        QuizzardDbContext db, Guid id, bool asNoTracking, CancellationToken cancellationToken)
    {
        var query = db.Packs.Include(p => p.Questions.OrderBy(q => q.Position));
        return (asNoTracking ? query.AsNoTracking() : query)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    internal static IEnumerable<Question> ToQuestions(Guid packId, IReadOnlyList<SaveQuestionRequest> questions) =>
        questions.Select((q, index) => new Question
        {
            Id = Guid.CreateVersion7(),
            PackId = packId,
            Position = index,
            Category = string.IsNullOrWhiteSpace(q.Category) ? DefaultCategory : q.Category.Trim(),
            Text = q.Text.Trim(),
            Choices = [.. q.Choices.Select(c => c.Trim())],
            CorrectIndex = q.CorrectIndex,
        });

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private static PackDetailResponse ToDetail(QuestionPack pack) => new(
        pack.Id,
        pack.Title,
        pack.Description,
        pack.CreatedAt,
        [.. pack.Questions
            .OrderBy(q => q.Position)
            .Select(q => new PackQuestionResponse(q.Id, q.Category, q.Text, q.Choices, q.CorrectIndex))]);
}
