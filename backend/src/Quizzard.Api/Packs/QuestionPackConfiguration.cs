using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Quizzard.Api.Packs;

internal sealed class QuestionPackConfiguration : IEntityTypeConfiguration<QuestionPack>
{
    public const int TitleMaxLength = 80;
    public const int DescriptionMaxLength = 300;

    public void Configure(EntityTypeBuilder<QuestionPack> builder)
    {
        builder.ToTable("question_packs");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Title).HasMaxLength(TitleMaxLength);
        builder.Property(p => p.Description).HasMaxLength(DescriptionMaxLength);

        // 1-N ilişki: paket silinince soruları da silinir (cascade).
        // Soru tek başına anlamsız; sahipsiz soru bırakmak istemiyoruz.
        builder.HasMany(p => p.Questions)
            .WithOne()
            .HasForeignKey(q => q.PackId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
