using Quizzard.Api.Questions;

namespace Quizzard.Api.Packs;

/// <summary>
/// Soru paketi: bir temanın soruları (ör. "Yazılım", "90'lar"). Her soru tam olarak bir pakete aittir.
/// </summary>
public sealed class QuestionPack
{
    public Guid Id { get; init; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public List<Question> Questions { get; init; } = [];
}
