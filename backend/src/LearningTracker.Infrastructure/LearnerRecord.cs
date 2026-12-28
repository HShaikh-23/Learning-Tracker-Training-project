namespace LearningTracker.Infrastructure;

public sealed class LearnerRecord
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
}
