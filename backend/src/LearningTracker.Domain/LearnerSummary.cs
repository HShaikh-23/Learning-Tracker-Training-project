namespace LearningTracker.Domain;

public sealed class LearnerSummary
{
    private LearnerSummary(Guid learnerId, int percentComplete, int overdueCount)
    {
        LearnerId = learnerId;
        PercentComplete = percentComplete;
        OverdueCount = overdueCount;
    }

    public Guid LearnerId { get; }
    public int PercentComplete { get; }
    public int OverdueCount { get; }

    public static LearnerSummary Calculate(Guid learnerId, IEnumerable<Course> courses, DateOnly todayUtc)
    {
        if (learnerId == Guid.Empty)
        {
            throw new ArgumentException("A learner is required.", nameof(learnerId));
        }

        ArgumentNullException.ThrowIfNull(courses);
        var total = 0;
        var completed = 0;
        var overdue = 0;
        foreach (var course in courses)
        {
            if (course is null)
            {
                throw new ArgumentException("Courses cannot contain null entries.", nameof(courses));
            }

            if (course.LearnerId != learnerId)
            {
                continue;
            }

            total++;
            if (course.Status == CourseStatus.Completed)
            {
                completed++;
            }
            else if (course.DueDate < todayUtc)
            {
                overdue++;
            }
        }

        var percent = total == 0
            ? 0
            : (int)Math.Round(completed * 100m / total, MidpointRounding.AwayFromZero);

        return new LearnerSummary(learnerId, percent, overdue);
    }
}
