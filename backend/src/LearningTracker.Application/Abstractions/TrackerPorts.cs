namespace LearningTracker.Application.Abstractions;

public sealed record LearnerData(Guid Id, string Name, string Email, string NormalizedEmail);
public sealed record CourseData(Guid Id, Guid LearnerId, string Title, string Status, DateOnly DueDate);
public sealed record SummaryData(Guid LearnerId, int PercentComplete, int OverdueCount);

public sealed class DuplicateEmailException(string email, Exception? innerException = null)
    : Exception($"The email address '{email}' is already in use.", innerException);

public interface ILearnerStore
{
    Task<IReadOnlyList<LearnerData>> ListAsync(CancellationToken cancellationToken);
    Task<LearnerData?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(LearnerData learner, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(LearnerData learner, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public interface ICourseStore
{
    Task<IReadOnlyList<CourseData>> ListAsync(Guid learnerId, CancellationToken cancellationToken);
    Task<CourseData?> GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken);
    Task AddAsync(CourseData course, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(CourseData course, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken);
}

public interface ITrackerRules
{
    LearnerData CreateLearner(string name, string email);
    LearnerData UpdateLearner(LearnerData existing, string name, string email);
    CourseData CreateCourse(Guid learnerId, string title, string status, DateOnly dueDate);
    CourseData UpdateCourse(CourseData existing, string title, string status, DateOnly dueDate);
    SummaryData CalculateSummary(Guid learnerId, IReadOnlyList<CourseData> courses, DateOnly todayUtc);
}
