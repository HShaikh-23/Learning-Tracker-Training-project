namespace LearningTracker.Api.Contracts;

public interface ISummaryApi
{
    Task<LearnerSummaryResponse?> GetAsync(Guid learnerId, CancellationToken cancellationToken);
}
