using FluentAssertions;
using LearningTracker.Application;
using LearningTracker.Application.Abstractions;

namespace LearningTracker.Domain.Tests;

public class LearnerServiceTests
{
    [Fact]
    public async Task CrudValidatesAndPreservesIdentityAndConflicts()
    {
        var store = new TestStore();
        var service = new LearnerService(store, new TestRules());
        var first = await service.CreateAsync(" Alice ", " Alice@example.com ");
        first.Name.Should().Be("Alice");
        (await service.GetAsync(first.Id)).Should().Be(first);
        (await service.ListAsync()).Should().ContainSingle();
        var updated = await service.UpdateAsync(first.Id, "Alice Smith", "ALICE@example.com");
        updated!.Id.Should().Be(first.Id);
        var conflict = async () => await service.CreateAsync("Other", "alice@EXAMPLE.com");
        await conflict.Should().ThrowAsync<DuplicateEmailException>();
        var invalid = async () => await service.CreateAsync(" ", "valid@example.com");
        await invalid.Should().ThrowAsync<ArgumentException>();
        (await service.UpdateAsync(Guid.NewGuid(), "Missing", "missing@example.com")).Should().BeNull();
        (await service.DeleteAsync(first.Id)).Should().BeTrue();
        (await service.DeleteAsync(first.Id)).Should().BeFalse();
    }
}
