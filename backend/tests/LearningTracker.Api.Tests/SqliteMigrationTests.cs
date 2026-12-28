using FluentAssertions;
using LearningTracker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace LearningTracker.Api.Tests;

public class SqliteMigrationTests
{
    [Fact]
    public async Task InitialMigrationCreatesEmptySchemaWithIntegrityConstraints()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.MigrateAsync();
        (await db.Database.GetAppliedMigrationsAsync()).Should().ContainSingle();
        (await db.InitializationStates.CountAsync()).Should().Be(0);
        var learners = new LearnerRepository(db);
        var owner = new LearnerRecord { Id = Guid.NewGuid(), Name = "One", Email = "one@example.com" };
        await learners.AddAsync(owner);
        var duplicate = async () => await learners.AddAsync(new LearnerRecord
            { Id = Guid.NewGuid(), Name = "Duplicate", Email = "ONE@example.com" });
        await duplicate.Should().ThrowAsync<DbUpdateException>();
        db.ChangeTracker.Clear();
        var courses = new CourseRepository(db);
        var missingOwner = async () => await courses.AddAsync(new CourseRecord
            { Id = Guid.NewGuid(), LearnerId = Guid.NewGuid(), Title = "Missing", Status = "NotStarted", DueDate = new DateOnly(2024, 1, 1) });
        await missingOwner.Should().ThrowAsync<DbUpdateException>();
        db.ChangeTracker.Clear();
        await courses.AddAsync(new CourseRecord
            { Id = Guid.NewGuid(), LearnerId = owner.Id, Title = "Course", Status = "InProgress", DueDate = new DateOnly(2024, 1, 1) });
        await learners.DeleteAsync(owner.Id);
        (await db.Courses.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ExistingEf9DatabasePreservesRecordsAndInitializationOnUpgrade()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        var learnerId = Guid.NewGuid();
        await using (var oldDatabase = new TrackerDbContext(options))
        {
            await oldDatabase.Database.MigrateAsync();
            await oldDatabase.Database.ExecuteSqlRawAsync(
                "UPDATE \"__EFMigrationsHistory\" SET \"ProductVersion\" = '9.0.23'");
            oldDatabase.Learners.Add(new LearnerRecord
            {
                Id = learnerId, Name = "Existing", Email = "existing@example.com",
                NormalizedEmail = "EXISTING@EXAMPLE.COM"
            });
            oldDatabase.Courses.Add(new CourseRecord
            {
                Id = Guid.NewGuid(), LearnerId = learnerId, Title = "Existing course",
                Status = "InProgress", DueDate = new DateOnly(2025, 6, 15)
            });
            oldDatabase.InitializationStates.Add(new InitializationState { Id = 1, Status = InitializationStatus.Completed });
            await oldDatabase.SaveChangesAsync();
        }

        await using var upgraded = new TrackerDbContext(options);
        await upgraded.Database.MigrateAsync();
        await SeedData.InitializeAsync(upgraded, new DateOnly(2026, 12, 25), NullLogger.Instance);
        (await upgraded.Learners.SingleAsync()).Name.Should().Be("Existing");
        var course = await upgraded.Courses.SingleAsync();
        course.LearnerId.Should().Be(learnerId);
        course.DueDate.Should().Be(new DateOnly(2025, 6, 15));
        (await upgraded.InitializationStates.SingleAsync()).Status.Should().Be(InitializationStatus.Completed);
    }
}
