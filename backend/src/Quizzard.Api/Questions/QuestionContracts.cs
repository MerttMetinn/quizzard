namespace Quizzard.Api.Questions;

/// <summary>İstemciye giden soru: doğru cevap bilgisi yok.</summary>
public sealed record QuestionResponse(
    Guid Id,
    string Category,
    string Text,
    IReadOnlyList<string> Choices);

public sealed record AnswerRequest(int ChoiceIndex);

public sealed record AnswerResponse(bool Correct, int CorrectIndex);
