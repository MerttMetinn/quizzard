using Microsoft.AspNetCore.Http.HttpResults;

namespace Quizzard.Api.Questions;

public static class QuestionEndpoints
{
    public static IEndpointRouteBuilder MapQuestionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/questions").WithTags("Questions");

        group.MapGet("/random", GetRandom).WithName("GetRandomQuestion");
        group.MapPost("/{id:guid}/answer", Answer).WithName("AnswerQuestion");

        return app;
    }

    internal static Ok<QuestionResponse> GetRandom(IQuestionBank bank)
    {
        var q = bank.GetRandom();
        return TypedResults.Ok(new QuestionResponse(q.Id, q.Category, q.Text, q.Choices));
    }

    internal static Results<Ok<AnswerResponse>, NotFound, ValidationProblem> Answer(
        Guid id,
        AnswerRequest request,
        IQuestionBank bank)
    {
        var question = bank.Find(id);
        if (question is null)
        {
            return TypedResults.NotFound();
        }

        if (request.ChoiceIndex < 0 || request.ChoiceIndex >= question.Choices.Count)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(AnswerRequest.ChoiceIndex)] =
                    [$"ChoiceIndex 0 ile {question.Choices.Count - 1} arasında olmalı."],
            });
        }

        var correct = request.ChoiceIndex == question.CorrectIndex;
        return TypedResults.Ok(new AnswerResponse(correct, question.CorrectIndex));
    }
}
