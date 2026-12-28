using FluentAssertions;

namespace LearningTracker.Domain.Tests;

public class LearnerTests
{
    [Fact]
    public void CreationTrimsValuesAndNormalizesEmail()
    {
        var learner = new Learner("  Alex  ", "  Alex@Example.com  ");

        learner.Id.Should().NotBeEmpty();
        learner.Name.Should().Be("Alex");
        learner.Email.Should().Be("Alex@Example.com");
        learner.NormalizedEmail.Should().Be("ALEX@EXAMPLE.COM");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EmptyNamesAreRejected(string name)
    {
        var action = () => new Learner(name, "alex@example.com");
        action.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("not-an-email")]
    [InlineData("Alex <alex@example.com>")]
    public void InvalidEmailsAreRejected(string email)
    {
        var action = () => new Learner("Alex", email);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdatePreservesIdentityAndDoesNotPartiallyApplyInvalidChanges()
    {
        var learner = new Learner("Alex", "alex@example.com");
        var id = learner.Id;

        learner.Update(" Alex Lee ", " NEW@example.com ");
        learner.Id.Should().Be(id);
        learner.Name.Should().Be("Alex Lee");
        learner.NormalizedEmail.Should().Be("NEW@EXAMPLE.COM");

        var action = () => learner.Update("Changed", "invalid");
        action.Should().Throw<ArgumentException>();
        learner.Name.Should().Be("Alex Lee");
        learner.Email.Should().Be("NEW@example.com");
    }
}
