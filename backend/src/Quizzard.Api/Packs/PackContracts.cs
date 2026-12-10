using System.ComponentModel.DataAnnotations;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Packs;

/// <summary>Paket listesindeki bir satır.</summary>
public sealed record PackSummaryResponse(
    Guid Id,
    string Title,
    string? Description,
    int QuestionCount,
    DateTimeOffset CreatedAt);

/// <summary>
/// Paket ve tüm soruları, doğru cevaplarla birlikte. Yalnızca editör içindir;
/// oyun sırasında oyuncuya giden soru <see cref="QuestionResponse"/>'dur (cevapsız).
/// </summary>
public sealed record PackDetailResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PackQuestionResponse> Questions);

public sealed record PackQuestionResponse(
    Guid Id,
    string Category,
    string Text,
    IReadOnlyList<string> Choices,
    int CorrectIndex);

/// <summary>Tek kişilik oyun turu: paketin soruları karışık sırayla, doğru cevaplar olmadan.</summary>
public sealed record PackPlayResponse(
    Guid Id,
    string Title,
    IReadOnlyList<QuestionResponse> Questions);

/// <summary>Paket oluşturma ve güncelleme isteği. Güncellemede soru listesi bütünüyle yenisiyle değişir.</summary>
public sealed record SavePackRequest(
    [property: Required(ErrorMessage = "Başlık zorunlu.")]
    [property: StringLength(QuestionPackConfiguration.TitleMaxLength, MinimumLength = 1,
        ErrorMessage = "Başlık 1-80 karakter olmalı.")]
    string Title,
    [property: StringLength(QuestionPackConfiguration.DescriptionMaxLength,
        ErrorMessage = "Açıklama en fazla 300 karakter olabilir.")]
    string? Description,
    [property: Required(ErrorMessage = "Soru listesi zorunlu.")]
    [property: Length(SavePackRequest.MinQuestions, SavePackRequest.MaxQuestions,
        ErrorMessage = "Pakette 1-200 soru olmalı.")]
    IReadOnlyList<SaveQuestionRequest> Questions)
{
    public const int MinQuestions = 1;
    public const int MaxQuestions = 200;
}

public sealed record SaveQuestionRequest(
    [property: StringLength(QuestionConfiguration.CategoryMaxLength,
        ErrorMessage = "Kategori en fazla 50 karakter olabilir.")]
    string? Category,
    [property: Required(ErrorMessage = "Soru metni zorunlu.")]
    [property: StringLength(QuestionConfiguration.TextMaxLength, MinimumLength = 1,
        ErrorMessage = "Soru metni 1-500 karakter olmalı.")]
    string Text,
    [property: Required(ErrorMessage = "Şıklar zorunlu.")]
    [property: Length(SaveQuestionRequest.MinChoices, SaveQuestionRequest.MaxChoices,
        ErrorMessage = "Her soruda 2-6 şık olmalı.")]
    IReadOnlyList<string> Choices,
    int CorrectIndex) : IValidatableObject
{
    public const int MinChoices = 2;
    public const int MaxChoices = 6;
    public const int ChoiceMaxLength = 200;

    // Öznitelikle (attribute) ifade edilemeyen, alanlar arası kurallar.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Choices is null)
        {
            yield break;
        }

        if (Choices.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > ChoiceMaxLength))
        {
            yield return new ValidationResult(
                "Şıklar boş olamaz ve en fazla 200 karakter olabilir.", [nameof(Choices)]);
        }

        if (Choices.Select(c => c?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Choices.Count)
        {
            yield return new ValidationResult("Aynı şık iki kez yazılamaz.", [nameof(Choices)]);
        }

        if (CorrectIndex < 0 || CorrectIndex >= Choices.Count)
        {
            yield return new ValidationResult(
                "Doğru cevap şıklardan biri olmalı.", [nameof(CorrectIndex)]);
        }
    }
}
