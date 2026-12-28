namespace LearningTracker.Api.Contracts;

public interface ILearnerApi
{
    Task<IReadOnlyList<LearnerResponse>> ListAsync(CancellationToken cancellationToken);
    Task<LearnerResponse?> GetAsync(Guid learnerId, CancellationToken cancellationToken);
    Task<LearnerResponse> CreateAsync(LearnerInput input, CancellationToken cancellationToken);
    Task<LearnerResponse?> UpdateAsync(Guid learnerId, LearnerInput input, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid learnerId, CancellationToken cancellationToken);
}
