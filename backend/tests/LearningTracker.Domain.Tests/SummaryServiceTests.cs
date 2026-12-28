using FluentAssertions;
using LearningTracker.Application;
using LearningTracker.Application.Abstractions;

namespace LearningTracker.Domain.Tests;

public class SummaryServiceTests
{
    [Fact]
    public async Task SummaryUsesOneUtcDateAndReturnsNullForMissingLearner()
    {
        var store = new TestStore();
        var rules = new TestRules();
        var learner = await new LearnerService(store, rules).CreateAsync("Owner", "owner@example.com");
        var courseService = new CourseService(store, store, rules);
        await courseService.CreateAsync(learner.Id, "Past", "NotStarted", new DateOnly(2025, 1, 1));
        await courseService.CreateAsync(learner.Id, "Today", "InProgress", new DateOnly(2025, 1, 2));
        await courseService.CreateAsync(learner.Id, "Done", "Completed", new DateOnly(2025, 1, 1));
        var clock = new CountingClock();
        var service = new SummaryService(store, store, rules, clock);
        (await service.GetAsync(Guid.NewGuid())).Should().BeNull();
        clock.Reads.Should().Be(0);
        var summary = await service.GetAsync(learner.Id);
        summary.Should().Be(new SummaryData(learner.Id, 33, 1));
        rules.SummaryDate.Should().Be(new DateOnly(2025, 1, 2));
        clock.Reads.Should().Be(1);
    }

    private sealed class CountingClock : IUtcClock
    {
        public int Reads { get; private set; }
        public DateTimeOffset UtcNow
        {
            get
            {
                Reads++;
                return new DateTimeOffset(2025, 1, 1, 19, 30, 0, TimeSpan.FromHours(-5));
            }
        }
    }
}
