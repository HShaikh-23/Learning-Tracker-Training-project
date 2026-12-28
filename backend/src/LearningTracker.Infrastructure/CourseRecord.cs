namespace LearningTracker.Infrastructure;

public sealed class CourseRecord
{
    public Guid Id { get; set; }
    public Guid LearnerId { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
    public DateOnly DueDate { get; set; }
}
