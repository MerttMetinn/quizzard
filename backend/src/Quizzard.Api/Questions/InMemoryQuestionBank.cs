namespace Quizzard.Api.Questions;

/// <summary>
/// Geçici soru deposu. Yol haritasındaki "Faz 1"de PostgreSQL + EF Core ile değiştirilecek.
/// </summary>
public sealed class InMemoryQuestionBank : IQuestionBank
{
    private static readonly Question[] Questions =
    [
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000001"), "Bilim",
            "Bir ahtapotun kaç kalbi vardır?",
            ["1", "2", "3", "8"], 2),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000002"), "Tarih",
            "İstanbul'un fethi hangi yılda gerçekleşti?",
            ["1453", "1071", "1299", "1517"], 0),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000003"), "Yazılım",
            "HTTP 418 durum kodunun anlamı nedir?",
            ["Not Found", "I'm a teapot", "Too Many Requests", "Gone"], 1),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000004"), "Coğrafya",
            "Türkiye'nin en uzun nehri hangisidir?",
            ["Fırat", "Sakarya", "Kızılırmak", "Dicle"], 2),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000005"), "Bilim",
            "Bal, doğru saklanırsa ne kadar süre bozulmadan kalabilir?",
            ["1 yıl", "10 yıl", "100 yıl", "Neredeyse sonsuza dek"], 3),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000006"), "Yazılım",
            "Git'te en son commit'i geri almak ama değişiklikleri korumak için hangi komut kullanılır?",
            ["git reset --soft HEAD~1", "git revert --hard", "git checkout HEAD", "git stash drop"], 0),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000007"), "Genel Kültür",
            "Satrançta oyunun başında hangi taş diğer taşların üzerinden atlayabilir?",
            ["Fil", "Kale", "At", "Vezir"], 2),
        new(Guid.Parse("8f1c2a4e-0001-4c1a-9d3e-000000000008"), "Bilim",
            "Işığın Güneş'ten Dünya'ya ulaşması yaklaşık ne kadar sürer?",
            ["8 saniye", "8 dakika", "8 saat", "Anında"], 1),
    ];

    private static readonly Dictionary<Guid, Question> ById = Questions.ToDictionary(q => q.Id);

    public Question GetRandom() => Questions[Random.Shared.Next(Questions.Length)];

    public Question? Find(Guid id) => ById.GetValueOrDefault(id);
}
