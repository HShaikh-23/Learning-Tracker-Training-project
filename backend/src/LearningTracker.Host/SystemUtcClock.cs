using LearningTracker.Application.Abstractions;

namespace LearningTracker.Host;

internal sealed class SystemUtcClock : IUtcClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
