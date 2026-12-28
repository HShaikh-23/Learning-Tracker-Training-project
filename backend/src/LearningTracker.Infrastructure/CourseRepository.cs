using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Infrastructure;

public sealed class CourseRepository(TrackerDbContext db)
{
    public async Task AddAsync(CourseRecord course, CancellationToken cancellationToken = default)
    {
        course.Title = course.Title.Trim();
        db.Courses.Add(course);
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(course).State = EntityState.Detached;
    }

    public Task<CourseRecord?> GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken = default) =>
        db.Courses.AsNoTracking().SingleOrDefaultAsync(course => course.LearnerId == learnerId && course.Id == courseId, cancellationToken);

    public async Task<IReadOnlyList<CourseRecord>> ListAsync(Guid learnerId, CancellationToken cancellationToken = default) =>
        await db.Courses.AsNoTracking().Where(course => course.LearnerId == learnerId).ToListAsync(cancellationToken);

    public async Task<bool> UpdateAsync(CourseRecord course, CancellationToken cancellationToken = default)
    {
        var existing = await db.Courses.SingleOrDefaultAsync(
            item => item.Id == course.Id && item.LearnerId == course.LearnerId, cancellationToken);
        if (existing is null) return false;
        existing.Title = course.Title.Trim();
        existing.Status = course.Status;
        existing.DueDate = course.DueDate;
        await db.SaveChangesAsync(cancellationToken);
        db.Entry(existing).State = EntityState.Detached;
        return true;
    }

    public async Task<bool> DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var existing = await db.Courses.SingleOrDefaultAsync(
            course => course.Id == courseId && course.LearnerId == learnerId, cancellationToken);
        if (existing is null) return false;
        db.Courses.Remove(existing);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
