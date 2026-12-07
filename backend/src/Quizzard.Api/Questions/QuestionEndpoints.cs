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

    internal static async Task<Results<Ok<QuestionResponse>, NotFound>> GetRandom(
        IQuestionBank bank,
        CancellationToken cancellationToken)
    {
        var q = await bank.GetRandomAsync(cancellationToken);
        if (q is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new QuestionResponse(q.Id, q.Category, q.Text, q.Choices));
    }

    internal static async Task<Results<Ok<AnswerResponse>, NotFound, ValidationProblem>> Answer(
        Guid id,
        AnswerRequest request,
        IQuestionBank bank,
        CancellationToken cancellationToken)
    {
        var question = await bank.FindAsync(id, cancellationToken);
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
