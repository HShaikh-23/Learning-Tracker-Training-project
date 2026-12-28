using FluentAssertions;
using LearningTracker.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LearningTracker.Api.Tests;

public class CoursePersistenceTests
{
    [Fact]
    public async Task PersistsUtcCalendarDateAndEnforcesOwnershipAndCascade()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var owner = new LearnerRecord { Id = Guid.NewGuid(), Name = "One", Email = "one@example.com" };
        var other = new LearnerRecord { Id = Guid.NewGuid(), Name = "Two", Email = "two@example.com" };
        await new LearnerRepository(db).AddAsync(owner);
        await new LearnerRepository(db).AddAsync(other);
        var courses = new CourseRepository(db);
        var course = new CourseRecord { Id = Guid.NewGuid(), LearnerId = owner.Id, Title = "C#", Status = "InProgress", DueDate = new DateOnly(2024, 2, 29) };
        await courses.AddAsync(course);
        db.ChangeTracker.Clear();

        (await courses.GetAsync(owner.Id, course.Id))!.DueDate.Should().Be(new DateOnly(2024, 2, 29));
        (await courses.GetAsync(other.Id, course.Id)).Should().BeNull();
        (await courses.DeleteAsync(other.Id, course.Id)).Should().BeFalse();
        (await courses.ListAsync(owner.Id)).Should().ContainSingle();
        course.Title = "Updated";
        course.Status = "Completed";
        (await courses.UpdateAsync(course)).Should().BeTrue();
        course.LearnerId = other.Id;
        (await courses.UpdateAsync(course)).Should().BeFalse();
        await new LearnerRepository(db).DeleteAsync(owner.Id);
        db.ChangeTracker.Clear();
        (await courses.ListAsync(owner.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task RejectsMissingOwnerAndInvalidStatus()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options;
        await using var db = new TrackerDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var courses = new CourseRepository(db);
        var invalid = async () => await courses.AddAsync(new CourseRecord
            { Id = Guid.NewGuid(), LearnerId = Guid.NewGuid(), Title = "Missing owner", Status = "NotStarted", DueDate = DateOnly.FromDateTime(DateTime.UtcNow) });
        await invalid.Should().ThrowAsync<DbUpdateException>();
        db.ChangeTracker.Clear();
        var owner = new LearnerRecord { Id = Guid.NewGuid(), Name = "One", Email = "one@example.com" };
        await new LearnerRepository(db).AddAsync(owner);
        var invalidStatus = async () => await courses.AddAsync(new CourseRecord
            { Id = Guid.NewGuid(), LearnerId = owner.Id, Title = "Invalid", Status = "Unknown", DueDate = DateOnly.FromDateTime(DateTime.UtcNow) });
        await invalidStatus.Should().ThrowAsync<DbUpdateException>();
    }
}
