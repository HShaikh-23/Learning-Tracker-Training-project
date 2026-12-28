using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using LearningTracker.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LearningTracker.Api.Tests;

public class SummaryEndpointsTests
{
    [Fact]
    public async Task ReturnsZerosForLearnerWithoutCourses()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);

        using var response = await client.GetAsync($"/api/learners/{learnerId}/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        summary.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(0);
        summary.RootElement.GetProperty("overdueCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task CalculatesFiftyPercentForTwoOfFourCompletedCourses()
    {
        await using var factory = new ApiFactory(new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);
        for (var index = 0; index < 4; index++)
        {
            await ApiTestHelpers.CreateCourseAsync(
                client,
                learnerId,
                $"Course {index}",
                index < 2 ? "Completed" : "InProgress",
                "2025-06-16");
        }

        using var response = await client.GetAsync($"/api/learners/{learnerId}/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        summary.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(50);
        summary.RootElement.GetProperty("overdueCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task UsesUtcCalendarDateAndExcludesCompletedPastDueCourses()
    {
        await using var factory = new ApiFactory(new DateTimeOffset(2025, 6, 15, 0, 30, 0, TimeSpan.FromHours(2)));
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);
        await ApiTestHelpers.CreateCourseAsync(client, learnerId, "UTC yesterday", "InProgress", "2025-06-13");
        await ApiTestHelpers.CreateCourseAsync(client, learnerId, "Due today", "Completed", "2025-06-14");
        await ApiTestHelpers.CreateCourseAsync(client, learnerId, "UTC tomorrow", "NotStarted", "2025-06-15");

        using var response = await client.GetAsync($"/api/learners/{learnerId}/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        summary.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(33);
        summary.RootElement.GetProperty("overdueCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task DoesNotCountIncompleteCourseDueTodayAsOverdue()
    {
        await using var factory = new ApiFactory(new DateTimeOffset(2025, 6, 15, 0, 30, 0, TimeSpan.FromHours(2)));
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);
        await ApiTestHelpers.CreateCourseAsync(client, learnerId, "Due today", "InProgress", "2025-06-14");

        using var response = await client.GetAsync($"/api/learners/{learnerId}/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        summary.RootElement.GetProperty("overdueCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task RoundsOneOfEightCompletedCoursesToThirteenPercent()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);
        for (var index = 0; index < 8; index++)
        {
            await ApiTestHelpers.CreateCourseAsync(
                client,
                learnerId,
                $"Course {index}",
                index == 0 ? "Completed" : "NotStarted",
                "2025-06-30");
        }

        using var response = await client.GetAsync($"/api/learners/{learnerId}/summary");

        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        summary.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(13);
    }

    [Fact]
    public async Task CalculatesSummaryForOneThousandCourses()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
            db.Courses.AddRange(Enumerable.Range(0, 1000).Select(index => new CourseRecord
            {
                Id = Guid.NewGuid(),
                LearnerId = learnerId,
                Title = $"Course {index}",
                Status = index == 0 ? "Completed" : "InProgress",
                DueDate = index == 0 ? new DateOnly(2025, 6, 1) : new DateOnly(2025, 6, 14)
            }));
            await db.SaveChangesAsync();
        }

        using var response = await client.GetAsync($"/api/learners/{learnerId}/summary");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        summary.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(0);
        summary.RootElement.GetProperty("overdueCount").GetInt32().Should().Be(999);
    }

    [Fact]
    public async Task ReturnsNotFoundForUnknownLearner()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/learners/{Guid.NewGuid()}/summary");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }
}
