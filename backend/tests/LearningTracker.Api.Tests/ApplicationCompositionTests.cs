using FluentAssertions;
using LearningTracker.Application;
using LearningTracker.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace LearningTracker.Api.Tests;

public class ApplicationCompositionTests
{
    [Fact]
    public async Task ServicesUseRealDomainRulesAndSqliteRepositories()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tracker-services-{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Tracker", $"Data Source={path};Pooling=False"));
            using var scope = factory.Services.CreateScope();
            var learners = scope.ServiceProvider.GetRequiredService<LearnerService>();
            var courses = scope.ServiceProvider.GetRequiredService<CourseService>();
            var summaries = scope.ServiceProvider.GetRequiredService<SummaryService>();
            var owner = await learners.CreateAsync(" Alice ", " Alice@Example.com ");
            owner.Name.Should().Be("Alice");
            var other = await learners.CreateAsync("Bob", "bob@example.com");
            var conflict = async () => await learners.CreateAsync("Another", "alice@example.com");
            await conflict.Should().ThrowAsync<DuplicateEmailException>();
            var updateConflict = async () => await learners.UpdateAsync(other.Id, "Bob", "ALICE@example.com");
            await updateConflict.Should().ThrowAsync<DuplicateEmailException>();
            (await learners.GetAsync(other.Id))!.Email.Should().Be("bob@example.com");
            var invalidName = async () => await learners.CreateAsync(" ", "valid@example.com");
            await invalidName.Should().ThrowAsync<ArgumentException>();
            var same = await learners.UpdateAsync(owner.Id, "Alice Smith", "alice@example.com");
            same!.Id.Should().Be(owner.Id);
            var date = new DateOnly(2000, 1, 1);
            var course = await courses.CreateAsync(owner.Id, " Course ", "NotStarted", date);
            course!.Title.Should().Be("Course");
            var invalid = async () => await courses.CreateAsync(owner.Id, "Course", "0", date);
            await invalid.Should().ThrowAsync<ArgumentException>();
            (await courses.GetAsync(other.Id, course.Id)).Should().BeNull();
            (await courses.DeleteAsync(other.Id, course.Id)).Should().BeFalse();
            (await summaries.GetAsync(owner.Id)).Should().Be(new SummaryData(owner.Id, 0, 1));
            await courses.UpdateAsync(owner.Id, course.Id, "Done", "Completed", date);
            (await summaries.GetAsync(owner.Id)).Should().Be(new SummaryData(owner.Id, 100, 0));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
