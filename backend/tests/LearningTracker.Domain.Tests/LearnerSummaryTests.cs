using FluentAssertions;

namespace LearningTracker.Domain.Tests;

public class LearnerSummaryTests
{
    private static readonly DateOnly Today = new(2026, 12, 24);
    private readonly Guid _learnerId = Guid.NewGuid();

    [Fact]
    public void EmptyCoursesProduceZeroSummary()
    {
        var summary = LearnerSummary.Calculate(_learnerId, [], Today);

        summary.LearnerId.Should().Be(_learnerId);
        summary.PercentComplete.Should().Be(0);
        summary.OverdueCount.Should().Be(0);
    }

    [Fact]
    public void HalfPercentRoundsAwayFromZero()
    {
        var courses = Enumerable.Range(0, 8)
            .Select(i => Create(i == 0 ? CourseStatus.Completed : CourseStatus.NotStarted, Today))
            .ToArray();

        LearnerSummary.Calculate(_learnerId, courses, Today).PercentComplete.Should().Be(13);
    }

    [Fact]
    public void OverdueUsesUtcDateAndIgnoresCompletedOrOtherLearnersCourses()
    {
        Course[] courses =
        [
            Create(CourseStatus.NotStarted, Today.AddDays(-1)),
            Create(CourseStatus.InProgress, Today),
            Create(CourseStatus.NotStarted, Today.AddDays(1)),
            Create(CourseStatus.Completed, Today.AddDays(-1)),
            new Course(Guid.NewGuid(), "Other", CourseStatus.InProgress, Today.AddDays(-1))
        ];

        var summary = LearnerSummary.Calculate(_learnerId, courses, Today);

        summary.PercentComplete.Should().Be(25);
        summary.OverdueCount.Should().Be(1);
        LearnerSummary.Calculate(_learnerId, courses, Today.AddDays(1)).OverdueCount.Should().Be(2);
    }

    [Fact]
    public void CountsLargeCourseSetsCorrectly()
    {
        var courses = Enumerable.Range(0, 1000)
            .Select(i => Create(i < 250 ? CourseStatus.Completed : CourseStatus.InProgress,
                i < 650 ? Today.AddDays(-1) : Today))
            .ToArray();

        var summary = LearnerSummary.Calculate(_learnerId, courses, Today);

        summary.PercentComplete.Should().Be(25);
        summary.OverdueCount.Should().Be(400);
    }

    [Fact]
    public void InvalidInputsAreRejected()
    {
        var invalidLearner = () => LearnerSummary.Calculate(Guid.Empty, [], Today);
        var missingCourses = () => LearnerSummary.Calculate(_learnerId, null!, Today);

        invalidLearner.Should().Throw<ArgumentException>();
        missingCourses.Should().Throw<ArgumentNullException>();
    }

    private Course Create(CourseStatus status, DateOnly dueDate) =>
        new(_learnerId, "Course", status, dueDate);
}
