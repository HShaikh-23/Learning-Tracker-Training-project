using LearningTracker.Application.Abstractions;
using LearningTracker.Domain;

namespace LearningTracker.Domain.Tests;

internal sealed class TestStore : ILearnerStore, ICourseStore
{
    public Dictionary<Guid, LearnerData> Learners { get; } = [];
    public Dictionary<Guid, CourseData> Courses { get; } = [];

    Task<IReadOnlyList<LearnerData>> ILearnerStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LearnerData>>(Learners.Values.ToList());
    Task<LearnerData?> ILearnerStore.GetAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Learners.GetValueOrDefault(id));
    Task ILearnerStore.AddAsync(LearnerData learner, CancellationToken cancellationToken)
    {
        EnsureUnique(learner);
        Learners.Add(learner.Id, learner);
        return Task.CompletedTask;
    }
    Task<bool> ILearnerStore.UpdateAsync(LearnerData learner, CancellationToken cancellationToken)
    {
        if (!Learners.ContainsKey(learner.Id)) return Task.FromResult(false);
        EnsureUnique(learner);
        Learners[learner.Id] = learner;
        return Task.FromResult(true);
    }
    Task<bool> ILearnerStore.DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Learners.Remove(id));
    Task<IReadOnlyList<CourseData>> ICourseStore.ListAsync(Guid learnerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CourseData>>(Courses.Values.Where(x => x.LearnerId == learnerId).ToList());
    Task<CourseData?> ICourseStore.GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(Courses.TryGetValue(courseId, out var course) && course.LearnerId == learnerId ? course : null);
    Task ICourseStore.AddAsync(CourseData course, CancellationToken cancellationToken)
    {
        Courses.Add(course.Id, course);
        return Task.CompletedTask;
    }
    Task<bool> ICourseStore.UpdateAsync(CourseData course, CancellationToken cancellationToken)
    {
        if (!Courses.TryGetValue(course.Id, out var existing) || existing.LearnerId != course.LearnerId)
            return Task.FromResult(false);
        Courses[course.Id] = course;
        return Task.FromResult(true);
    }
    Task<bool> ICourseStore.DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(Courses.TryGetValue(courseId, out var course) && course.LearnerId == learnerId && Courses.Remove(courseId));

    private void EnsureUnique(LearnerData learner)
    {
        if (Learners.Values.Any(x => x.Id != learner.Id && x.NormalizedEmail == learner.NormalizedEmail))
            throw new DuplicateEmailException(learner.Email);
    }
}

internal sealed class TestRules : ITrackerRules
{
    public DateOnly? SummaryDate { get; private set; }
    public LearnerData CreateLearner(string name, string email)
    {
        var learner = new Learner(name, email);
        return new LearnerData(learner.Id, learner.Name, learner.Email, learner.NormalizedEmail);
    }
    public LearnerData UpdateLearner(LearnerData existing, string name, string email)
    {
        var learner = new Learner(name, email);
        return existing with { Name = learner.Name, Email = learner.Email, NormalizedEmail = learner.NormalizedEmail };
    }
    public CourseData CreateCourse(Guid learnerId, string title, string status, DateOnly dueDate)
    {
        var course = new Course(learnerId, title, Enum.Parse<CourseStatus>(status), dueDate);
        return new CourseData(course.Id, learnerId, course.Title, course.Status.ToString(), course.DueDate);
    }
    public CourseData UpdateCourse(CourseData existing, string title, string status, DateOnly dueDate) =>
        CreateCourse(existing.LearnerId, title, status, dueDate) with { Id = existing.Id };
    public SummaryData CalculateSummary(Guid learnerId, IReadOnlyList<CourseData> courses, DateOnly todayUtc)
    {
        SummaryDate = todayUtc;
        var domainCourses = courses.Select(course => new Course(course.LearnerId, course.Title,
            Enum.Parse<CourseStatus>(course.Status), course.DueDate));
        var summary = LearnerSummary.Calculate(learnerId, domainCourses, todayUtc);
        return new SummaryData(learnerId, summary.PercentComplete, summary.OverdueCount);
    }
}
