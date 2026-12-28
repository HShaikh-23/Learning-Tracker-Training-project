using LearningTracker.Api.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace LearningTracker.Api;

public static class LearnerEndpoints
{
    public static void MapLearnerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var learners = endpoints.MapGroup("/api/learners").WithTags("Learners");

        learners.MapGet("", async Task<Ok<IReadOnlyList<LearnerResponse>>> (
                ILearnerApi api,
                CancellationToken cancellationToken) =>
                TypedResults.Ok(await api.ListAsync(cancellationToken)))
            .WithName("listLearners")
            .WithSummary("List learners")
            .WithDescription("Returns all learners, or an empty list when none exist.")
            .Produces<IReadOnlyList<LearnerResponse>>(StatusCodes.Status200OK);

        learners.MapPost("", async Task<Created<LearnerResponse>> (
                LearnerInput input,
                ILearnerApi api,
                CancellationToken cancellationToken) =>
            {
                var learner = await api.CreateAsync(input, cancellationToken);
                return TypedResults.Created($"/api/learners/{learner.Id}", learner);
            })
            .WithName("createLearner")
            .WithSummary("Create a learner")
            .WithDescription("Creates a learner after validating the name and email.")
            .Produces<LearnerResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        learners.MapGet("/{learnerId:guid}", async Task<Results<Ok<LearnerResponse>, ProblemHttpResult>> (
                Guid learnerId,
                ILearnerApi api,
                CancellationToken cancellationToken) =>
            {
                var learner = await api.GetAsync(learnerId, cancellationToken);
                return learner is null
                    ? ProblemResponses.NotFound("The learner was not found.")
                    : TypedResults.Ok(learner);
            })
            .WithName("getLearner")
            .WithSummary("Retrieve a learner")
            .WithDescription("Returns the learner identified by the supplied ID.")
            .Produces<LearnerResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        learners.MapPut("/{learnerId:guid}", async Task<Results<Ok<LearnerResponse>, ProblemHttpResult>> (
                Guid learnerId,
                LearnerInput input,
                ILearnerApi api,
                CancellationToken cancellationToken) =>
            {
                var learner = await api.UpdateAsync(learnerId, input, cancellationToken);
                return learner is null
                    ? ProblemResponses.NotFound("The learner was not found.")
                    : TypedResults.Ok(learner);
            })
            .WithName("updateLearner")
            .WithSummary("Replace a learner's name and email")
            .WithDescription("Updates the learner's name and email.")
            .Produces<LearnerResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        learners.MapDelete("/{learnerId:guid}", async Task<Results<NoContent, ProblemHttpResult>> (
                Guid learnerId,
                ILearnerApi api,
                CancellationToken cancellationToken) =>
            {
                return await api.DeleteAsync(learnerId, cancellationToken)
                    ? TypedResults.NoContent()
                    : ProblemResponses.NotFound("The learner was not found.");
            })
            .WithName("deleteLearner")
            .WithSummary("Delete a learner and associated courses")
            .WithDescription("Deletes the learner and relies on the configured database cascade for courses.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
