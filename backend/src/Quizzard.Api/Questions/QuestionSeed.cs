using Microsoft.EntityFrameworkCore;

namespace Quizzard.Api.Questions;

/// <summary>
/// Başlangıç soruları. Tablo boşsa eklenir; dolu bir veritabanına dokunmaz (idempotent).
/// EF Core'un UseSeeding/UseAsyncSeeding kancalarından çağrılır.
/// </summary>
internal static class QuestionSeed
{
    public static IReadOnlyList<Question> Questions { get; } =
    [
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000001", "Bilim",
            "Bir ahtapotun kaç kalbi vardır?",
            ["1", "2", "3", "8"], 2),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000002", "Tarih",
            "İstanbul'un fethi hangi yılda gerçekleşti?",
            ["1453", "1071", "1299", "1517"], 0),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000003", "Yazılım",
            "HTTP 418 durum kodunun anlamı nedir?",
            ["Not Found", "I'm a teapot", "Too Many Requests", "Gone"], 1),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000004", "Coğrafya",
            "Türkiye'nin en uzun nehri hangisidir?",
            ["Fırat", "Sakarya", "Kızılırmak", "Dicle"], 2),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000005", "Bilim",
            "Bal, doğru saklanırsa ne kadar süre bozulmadan kalabilir?",
            ["1 yıl", "10 yıl", "100 yıl", "Neredeyse sonsuza dek"], 3),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000006", "Yazılım",
            "Git'te en son commit'i geri almak ama değişiklikleri korumak için hangi komut kullanılır?",
            ["git reset --soft HEAD~1", "git revert --hard", "git checkout HEAD", "git stash drop"], 0),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000007", "Genel Kültür",
            "Satrançta oyunun başında hangi taş diğer taşların üzerinden atlayabilir?",
            ["Fil", "Kale", "At", "Vezir"], 2),
        Create("8f1c2a4e-0001-4c1a-9d3e-000000000008", "Bilim",
            "Işığın Güneş'ten Dünya'ya ulaşması yaklaşık ne kadar sürer?",
            ["8 saniye", "8 dakika", "8 saat", "Anında"], 1),
    ];

    public static void Seed(DbContext context)
    {
        var questions = context.Set<Question>();
        if (questions.Any())
        {
            return;
        }

        questions.AddRange(CreateCopies());
        context.SaveChanges();
    }

    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var questions = context.Set<Question>();
        if (await questions.AnyAsync(cancellationToken))
        {
            return;
        }

        questions.AddRange(CreateCopies());
        await context.SaveChangesAsync(cancellationToken);
    }

    // Her seed çağrısı yeni nesneler eklemeli: aynı nesne iki farklı DbContext'e eklenirse EF takip karışır.
    private static IEnumerable<Question> CreateCopies() =>
        Questions.Select(q => new Question
        {
            Id = q.Id,
            Category = q.Category,
            Text = q.Text,
            Choices = [.. q.Choices],
            CorrectIndex = q.CorrectIndex,
        });

    private static Question Create(string id, string category, string text, List<string> choices, int correctIndex) =>
        new()
        {
            Id = Guid.Parse(id),
            Category = category,
            Text = text,
            Choices = choices,
            CorrectIndex = correctIndex,
        };
}
