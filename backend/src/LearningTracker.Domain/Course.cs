namespace LearningTracker.Domain;

public sealed class Course
{
    public Course(Guid learnerId, string title, CourseStatus status, DateOnly dueDate)
    {
        if (learnerId == Guid.Empty)
        {
            throw new ArgumentException("A learner is required.", nameof(learnerId));
        }

        Id = Guid.NewGuid();
        LearnerId = learnerId;
        Title = ValidateTitle(title);
        Status = ValidateStatus(status);
        DueDate = dueDate;
    }

    public Guid Id { get; }
    public Guid LearnerId { get; }
    public string Title { get; private set; }
    public CourseStatus Status { get; private set; }
    public DateOnly DueDate { get; private set; }

    public void Update(string title, CourseStatus status, DateOnly dueDate)
    {
        var validatedTitle = ValidateTitle(title);
        var validatedStatus = ValidateStatus(status);
        Title = validatedTitle;
        Status = validatedStatus;
        DueDate = dueDate;
    }

    private static string ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A course title is required.", nameof(title));
        }

        return title.Trim();
    }

    private static CourseStatus ValidateStatus(CourseStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Invalid course status.");
        }

        return status;
    }
}
