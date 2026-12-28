using LearningTracker.Application.Abstractions;
using LearningTracker.Domain;

namespace LearningTracker.Host;

public sealed class TrackerRulesAdapter : ITrackerRules
{
    public LearnerData CreateLearner(string name, string email)
    {
        var learner = new Learner(name, email);
        return new LearnerData(learner.Id, learner.Name, learner.Email, learner.NormalizedEmail);
    }

    public LearnerData UpdateLearner(LearnerData existing, string name, string email)
    {
        var learner = new Learner(existing.Name, existing.Email);
        learner.Update(name, email);
        return new LearnerData(existing.Id, learner.Name, learner.Email, learner.NormalizedEmail);
    }

    public CourseData CreateCourse(Guid learnerId, string title, string status, DateOnly dueDate)
    {
        var course = new Course(learnerId, title, ParseStatus(status), dueDate);
        return new CourseData(course.Id, course.LearnerId, course.Title, course.Status.ToString(), course.DueDate);
    }

    public CourseData UpdateCourse(CourseData existing, string title, string status, DateOnly dueDate)
    {
        var course = new Course(existing.LearnerId, existing.Title, ParseStatus(existing.Status), existing.DueDate);
        course.Update(title, ParseStatus(status), dueDate);
        return new CourseData(existing.Id, existing.LearnerId, course.Title, course.Status.ToString(), course.DueDate);
    }

    public SummaryData CalculateSummary(Guid learnerId, IReadOnlyList<CourseData> courses, DateOnly todayUtc)
    {
        var domainCourses = courses.Select(course => new Course(course.LearnerId, course.Title,
            ParseStatus(course.Status), course.DueDate));
        var summary = LearnerSummary.Calculate(learnerId, domainCourses, todayUtc);
        return new SummaryData(summary.LearnerId, summary.PercentComplete, summary.OverdueCount);
    }

    private static CourseStatus ParseStatus(string status) => status switch
    {
        nameof(CourseStatus.NotStarted) => CourseStatus.NotStarted,
        nameof(CourseStatus.InProgress) => CourseStatus.InProgress,
        nameof(CourseStatus.Completed) => CourseStatus.Completed,
        _ => throw new ArgumentException("Invalid course status.", nameof(status))
    };
}
