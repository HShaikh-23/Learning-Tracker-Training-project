using LearningTracker.Application.Abstractions;
using LearningTracker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Host;

public sealed class LearnerStoreAdapter(LearnerRepository repository) : ILearnerStore
{
    public async Task<IReadOnlyList<LearnerData>> ListAsync(CancellationToken cancellationToken) =>
        (await repository.ListAsync(cancellationToken)).Select(ToData).ToList();

    public async Task<LearnerData?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var learner = await repository.GetAsync(id, cancellationToken);
        return learner is null ? null : ToData(learner);
    }

    public async Task AddAsync(LearnerData learner, CancellationToken cancellationToken)
    {
        try
        {
            await repository.AddAsync(ToRecord(learner), cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueEmailViolation(exception))
        {
            DetachFailedEntries(exception);
            throw new DuplicateEmailException(learner.Email, exception);
        }
    }

    public async Task<bool> UpdateAsync(LearnerData learner, CancellationToken cancellationToken)
    {
        try
        {
            return await repository.UpdateAsync(ToRecord(learner), cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueEmailViolation(exception))
        {
            DetachFailedEntries(exception);
            throw new DuplicateEmailException(learner.Email, exception);
        }
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) => repository.DeleteAsync(id, cancellationToken);

    private static bool IsUniqueEmailViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 };

    private static void DetachFailedEntries(DbUpdateException exception)
    {
        foreach (var entry in exception.Entries) entry.State = EntityState.Detached;
    }

    private static LearnerData ToData(LearnerRecord learner) =>
        new(learner.Id, learner.Name, learner.Email, learner.NormalizedEmail);

    private static LearnerRecord ToRecord(LearnerData learner) => new()
    {
        Id = learner.Id, Name = learner.Name, Email = learner.Email, NormalizedEmail = learner.NormalizedEmail
    };
}

public sealed class CourseStoreAdapter(CourseRepository repository) : ICourseStore
{
    public async Task<IReadOnlyList<CourseData>> ListAsync(Guid learnerId, CancellationToken cancellationToken) =>
        (await repository.ListAsync(learnerId, cancellationToken)).Select(ToData).ToList();

    public async Task<CourseData?> GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken)
    {
        var course = await repository.GetAsync(learnerId, courseId, cancellationToken);
        return course is null ? null : ToData(course);
    }

    public Task AddAsync(CourseData course, CancellationToken cancellationToken) =>
        repository.AddAsync(ToRecord(course), cancellationToken);

    public Task<bool> UpdateAsync(CourseData course, CancellationToken cancellationToken) =>
        repository.UpdateAsync(ToRecord(course), cancellationToken);

    public Task<bool> DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken) =>
        repository.DeleteAsync(learnerId, courseId, cancellationToken);

    private static CourseData ToData(CourseRecord course) =>
        new(course.Id, course.LearnerId, course.Title, course.Status, course.DueDate);

    private static CourseRecord ToRecord(CourseData course) => new()
    {
        Id = course.Id, LearnerId = course.LearnerId, Title = course.Title, Status = course.Status, DueDate = course.DueDate
    };
}
