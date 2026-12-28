namespace LearningTracker.Application.Abstractions;

public interface IUtcClock
{
    DateTimeOffset UtcNow { get; }
}
