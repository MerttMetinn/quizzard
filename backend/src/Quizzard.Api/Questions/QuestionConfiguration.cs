using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Quizzard.Api.Questions;

/// <summary>
/// <see cref="Question"/> tablosunun şeması. Tablo/kolon adları snake_case'e
/// EFCore.NamingConventions tarafından çevrilir (Question.CorrectIndex -> questions.correct_index).
/// </summary>
internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public const int CategoryMaxLength = 50;
    public const int TextMaxLength = 500;

    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("questions", table =>
        {
            // Kural uygulamada da kontrol ediliyor; ama veritabanı son savunma hattı:
            // geçersiz bir doğru cevap indeksi tabloya hiç giremez.
            table.HasCheckConstraint(
                "ck_questions_correct_index_in_range",
                "correct_index >= 0 AND correct_index < cardinality(choices)");
        });

        builder.HasKey(q => q.Id);
        builder.Property(q => q.Category).HasMaxLength(CategoryMaxLength);
        builder.Property(q => q.Text).HasMaxLength(TextMaxLength);
        builder.Property(q => q.Choices).IsRequired();

        builder.HasIndex(q => q.Category);
        builder.HasIndex(q => new { q.PackId, q.Position });
    }
}
