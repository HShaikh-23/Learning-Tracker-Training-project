using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LearningTracker.Infrastructure;

public static class SeedData
{
    public static async Task InitializeAsync(TrackerDbContext db, DateOnly todayUtc, ILogger logger, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (await db.InitializationStates.AnyAsync(cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var populated = await db.Learners.AnyAsync(cancellationToken) || await db.Courses.AnyAsync(cancellationToken);
            if (!populated)
            {
                var first = Learner("Morgan Lee", "morgan@example.com");
                var second = Learner("Taylor Kim", "taylor@example.com");
                var third = Learner("Jordan Reed", "jordan@example.com");
                db.Learners.AddRange(first, second, third);
                db.Courses.AddRange(
                    Course(first.Id, "C# basics", "NotStarted", todayUtc.AddDays(-3)),
                    Course(first.Id, "SQL fundamentals", "InProgress", todayUtc.AddDays(-1)),
                    Course(first.Id, "Web foundations", "Completed", todayUtc.AddDays(-5)),
                    Course(first.Id, "APIs", "NotStarted", todayUtc),
                    Course(second.Id, "Testing", "Completed", todayUtc.AddDays(-2)),
                    Course(second.Id, "JavaScript", "InProgress", todayUtc.AddDays(1)),
                    Course(second.Id, "React", "NotStarted", todayUtc.AddDays(7)),
                    Course(second.Id, "TypeScript", "Completed", todayUtc.AddDays(10)));
                await db.SaveChangesAsync(cancellationToken);
            }

            db.InitializationStates.Add(new InitializationState
            {
                Id = 1,
                Status = populated ? InitializationStatus.Skipped : InitializationStatus.Completed
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Database initialization failed");
            throw;
        }
    }

    private static LearnerRecord Learner(string name, string email) => new()
    {
        Id = Guid.NewGuid(), Name = name, Email = email, NormalizedEmail = email.ToUpperInvariant()
    };

    private static CourseRecord Course(Guid learnerId, string title, string status, DateOnly dueDate) => new()
    {
        Id = Guid.NewGuid(), LearnerId = learnerId, Title = title, Status = status, DueDate = dueDate
    };
}
