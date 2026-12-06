namespace Quizzard.Api.Questions;

public interface IQuestionBank
{
    /// <summary>Rastgele bir soru; hiç soru yoksa <c>null</c>.</summary>
    Task<Question?> GetRandomAsync(CancellationToken cancellationToken);

    Task<Question?> FindAsync(Guid id, CancellationToken cancellationToken);
}
