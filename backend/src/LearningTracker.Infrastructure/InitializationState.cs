namespace LearningTracker.Infrastructure;

public enum InitializationStatus
{
    Completed = 1,
    Skipped = 2
}

public sealed class InitializationState
{
    public int Id { get; set; }
    public InitializationStatus Status { get; set; }
}
