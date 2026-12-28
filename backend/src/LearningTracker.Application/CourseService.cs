using LearningTracker.Application.Abstractions;

namespace LearningTracker.Application;

public sealed class CourseService(ILearnerStore learners, ICourseStore courses, ITrackerRules rules)
{
    public async Task<IReadOnlyList<CourseData>?> ListAsync(Guid learnerId, CancellationToken cancellationToken = default)
    {
        if (await learners.GetAsync(learnerId, cancellationToken) is null) return null;
        return await courses.ListAsync(learnerId, cancellationToken);
    }

    public Task<CourseData?> GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken = default) =>
        courses.GetAsync(learnerId, courseId, cancellationToken);

    public async Task<CourseData?> CreateAsync(Guid learnerId, string title, string status, DateOnly dueDate, CancellationToken cancellationToken = default)
    {
        if (await learners.GetAsync(learnerId, cancellationToken) is null) return null;
        var course = rules.CreateCourse(learnerId, title, status, dueDate);
        await courses.AddAsync(course, cancellationToken);
        return course;
    }

    public async Task<CourseData?> UpdateAsync(Guid learnerId, Guid courseId, string title, string status, DateOnly dueDate, CancellationToken cancellationToken = default)
    {
        var existing = await courses.GetAsync(learnerId, courseId, cancellationToken);
        if (existing is null) return null;
        var updated = rules.UpdateCourse(existing, title, status, dueDate);
        return await courses.UpdateAsync(updated, cancellationToken) ? updated : null;
    }

    public Task<bool> DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken = default) =>
        courses.DeleteAsync(learnerId, courseId, cancellationToken);
}
