namespace Quizzard.Api.Questions;

/// <summary>
/// Domain modeli ve veritabanı varlığı (entity). Doğru cevabı da içerdiği için istemciye asla
/// doğrudan gönderilmez; bkz. <see cref="QuestionResponse"/>.
/// </summary>
public sealed class Question
{
    public Guid Id { get; init; }

    /// <summary>Sorunun ait olduğu paket (<see cref="Packs.QuestionPack"/>).</summary>
    public Guid PackId { get; init; }

    /// <summary>Paket içindeki sırası (0'dan başlar). Editörde ve oyunda soru sırasını korur.</summary>
    public int Position { get; init; }

    public required string Category { get; init; }

    public required string Text { get; init; }

    /// <summary>PostgreSQL'de tek bir <c>text[]</c> kolonu olarak saklanır.</summary>
    public required List<string> Choices { get; init; }

    public int CorrectIndex { get; init; }
}
