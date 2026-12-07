using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Packs;
using Quizzard.Api.Questions;

namespace Quizzard.Api.Data;

public sealed class QuizzardDbContext(DbContextOptions<QuizzardDbContext> options) : DbContext(options)
{
    public DbSet<QuestionPack> Packs => Set<QuestionPack>();

    public DbSet<Question> Questions => Set<Question>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        // Bu assembly'deki tüm IEntityTypeConfiguration<T> sınıflarını bulup uygular.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(QuizzardDbContext).Assembly);
}
