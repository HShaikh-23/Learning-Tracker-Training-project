using FluentAssertions;

namespace LearningTracker.Domain.Tests;

public class CourseTests
{
    [Fact]
    public void CreationAndUpdatePreserveIdentityAndOwner()
    {
        var learnerId = Guid.NewGuid();
        var dueDate = new DateOnly(2026, 12, 24);
        var course = new Course(learnerId, "  Planning  ", CourseStatus.NotStarted, dueDate);
        var id = course.Id;

        course.Id.Should().NotBeEmpty();
        course.Title.Should().Be("Planning");
        course.Update(" Revised ", CourseStatus.Completed, dueDate.AddDays(1));
        course.Update(" Revised ", CourseStatus.InProgress, dueDate);

        course.Id.Should().Be(id);
        course.LearnerId.Should().Be(learnerId);
        course.Title.Should().Be("Revised");
        course.Status.Should().Be(CourseStatus.InProgress);
        course.DueDate.Should().Be(dueDate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EmptyTitlesAreRejected(string title)
    {
        var action = () => new Course(Guid.NewGuid(), title, CourseStatus.NotStarted, DateOnly.MinValue);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void InvalidOwnerAndStatusAreRejected()
    {
        var noOwner = () => new Course(Guid.Empty, "Course", CourseStatus.NotStarted, DateOnly.MinValue);
        var badStatus = () => new Course(Guid.NewGuid(), "Course", (CourseStatus)99, DateOnly.MinValue);

        noOwner.Should().Throw<ArgumentException>();
        badStatus.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void InvalidUpdatesDoNotPartiallyChangeCourse()
    {
        var dueDate = new DateOnly(2026, 12, 24);
        var course = new Course(Guid.NewGuid(), "Course", CourseStatus.NotStarted, dueDate);

        var action = () => course.Update("Changed", (CourseStatus)99, dueDate.AddDays(1));

        action.Should().Throw<ArgumentOutOfRangeException>();
        course.Title.Should().Be("Course");
        course.Status.Should().Be(CourseStatus.NotStarted);
        course.DueDate.Should().Be(dueDate);
    }
}
