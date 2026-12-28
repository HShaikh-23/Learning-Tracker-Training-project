using LearningTracker.Application.Abstractions;

namespace LearningTracker.Application;

public sealed class SummaryService(ILearnerStore learners, ICourseStore courses, ITrackerRules rules, IUtcClock clock)
{
    public async Task<SummaryData?> GetAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        if (await learners.GetAsync(learnerId, cancellationToken) is null) return null;
        var todayUtc = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var learnerCourses = await courses.ListAsync(learnerId, cancellationToken);
        return rules.CalculateSummary(learnerId, learnerCourses, todayUtc);
    }
}
