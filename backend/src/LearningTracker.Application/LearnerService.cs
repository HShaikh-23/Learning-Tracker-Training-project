using LearningTracker.Application.Abstractions;

namespace LearningTracker.Application;

public sealed class LearnerService(ILearnerStore learners, ITrackerRules rules)
{
    public Task<IReadOnlyList<LearnerData>> ListAsync(CancellationToken cancellationToken = default) =>
        learners.ListAsync(cancellationToken);

    public Task<LearnerData?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        learners.GetAsync(id, cancellationToken);

    public async Task<LearnerData> CreateAsync(string name, string email, CancellationToken cancellationToken = default)
    {
        var learner = rules.CreateLearner(name, email);
        await learners.AddAsync(learner, cancellationToken);
        return learner;
    }

    public async Task<LearnerData?> UpdateAsync(Guid id, string name, string email, CancellationToken cancellationToken = default)
    {
        var existing = await learners.GetAsync(id, cancellationToken);
        if (existing is null) return null;
        var updated = rules.UpdateLearner(existing, name, email);
        return await learners.UpdateAsync(updated, cancellationToken) ? updated : null;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        learners.DeleteAsync(id, cancellationToken);
}
