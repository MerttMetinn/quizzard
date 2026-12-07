using Microsoft.EntityFrameworkCore;
using Quizzard.Api.Data;

namespace Quizzard.Api.Questions;

public sealed class EfQuestionBank(QuizzardDbContext db) : IQuestionBank
{
    // AsNoTracking: yalnızca okuyoruz, EF'in değişiklik takibine gerek yok (daha hızlı, daha az bellek).
    // EF.Functions.Random() SQL'de "ORDER BY random()" olur. Küçük tablolar için yeterli;
    // binlerce soruda daha verimli bir yöntem gerekir.
    public Task<Question?> GetRandomAsync(CancellationToken cancellationToken) =>
        db.Questions
            .AsNoTracking()
            .OrderBy(_ => EF.Functions.Random())
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Question?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
}
