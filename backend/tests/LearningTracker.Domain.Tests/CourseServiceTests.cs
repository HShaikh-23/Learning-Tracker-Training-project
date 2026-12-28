using FluentAssertions;
using LearningTracker.Application;

namespace LearningTracker.Domain.Tests;

public class CourseServiceTests
{
    [Fact]
    public async Task CourseCrudRequiresOwnerAndRejectsCrossOwnerAccess()
    {
        var store = new TestStore();
        var rules = new TestRules();
        var learnerService = new LearnerService(store, rules);
        var owner = await learnerService.CreateAsync("Owner", "owner@example.com");
        var other = await learnerService.CreateAsync("Other", "other@example.com");
        var service = new CourseService(store, store, rules);
        var due = new DateOnly(2025, 1, 1);
        (await service.CreateAsync(Guid.NewGuid(), "Missing", "NotStarted", due)).Should().BeNull();
        (await service.ListAsync(Guid.NewGuid())).Should().BeNull();
        var course = await service.CreateAsync(owner.Id, " Intro ", "NotStarted", due);
        course!.Title.Should().Be("Intro");
        (await service.ListAsync(owner.Id)).Should().ContainSingle();
        (await service.GetAsync(other.Id, course.Id)).Should().BeNull();
        (await service.UpdateAsync(other.Id, course.Id, "Wrong", "Completed", due)).Should().BeNull();
        (await service.DeleteAsync(other.Id, course.Id)).Should().BeFalse();
        var updated = await service.UpdateAsync(owner.Id, course.Id, "Advanced", "Completed", due);
        updated!.Id.Should().Be(course.Id);
        updated.LearnerId.Should().Be(owner.Id);
        (await service.DeleteAsync(owner.Id, course.Id)).Should().BeTrue();
    }
}
