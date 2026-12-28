using LearningTracker.Api.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace LearningTracker.Api;

public static class SummaryEndpoints
{
    public static void MapSummaryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/learners/{learnerId:guid}/summary",
                async Task<Results<Ok<LearnerSummaryResponse>, ProblemHttpResult>> (
                    Guid learnerId,
                    ISummaryApi api,
                    CancellationToken cancellationToken) =>
                {
                    var summary = await api.GetAsync(learnerId, cancellationToken);
                    return summary is null
                        ? ProblemResponses.NotFound("The learner was not found.")
                        : TypedResults.Ok(summary);
                })
            .WithName("getLearnerSummary")
            .WithTags("Summary")
            .WithSummary("Retrieve calculated learner progress")
            .WithDescription("Returns completion percentage and overdue count calculated against today's UTC date.")
            .Produces<LearnerSummaryResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
