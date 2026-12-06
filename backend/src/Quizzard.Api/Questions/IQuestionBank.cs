namespace Quizzard.Api.Questions;

public interface IQuestionBank
{
    Question GetRandom();

    Question? Find(Guid id);
}
