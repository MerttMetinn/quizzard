namespace Quizzard.Api.Questions;

/// <summary>Domain modeli: doğru cevabı da içerir, istemciye asla doğrudan gönderilmez.</summary>
public sealed record Question(
    Guid Id,
    string Category,
    string Text,
    IReadOnlyList<string> Choices,
    int CorrectIndex);

/// <summary>İstemciye giden soru: doğru cevap bilgisi yok.</summary>
public sealed record QuestionResponse(
    Guid Id,
    string Category,
    string Text,
    IReadOnlyList<string> Choices);

public sealed record AnswerRequest(int ChoiceIndex);

public sealed record AnswerResponse(bool Correct, int CorrectIndex);
