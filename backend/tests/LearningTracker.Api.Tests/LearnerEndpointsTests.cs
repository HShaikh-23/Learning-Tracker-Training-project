using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using LearningTracker.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LearningTracker.Api.Tests;

public class LearnerEndpointsTests
{
    [Fact]
    public async Task ListsLearnersWithoutAuthentication()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();

        using var response = await client.GetAsync("/api/learners");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement[]>()).Should().BeEmpty();
    }

    [Fact]
    public async Task CreatesGetsUpdatesAndDeletesLearner()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();

        using var create = await client.PostAsJsonAsync("/api/learners", new
        {
            name = "  Alex Smith  ",
            email = "  Alex@Example.com  "
        });

        create.StatusCode.Should().Be(HttpStatusCode.Created);
        create.Headers.Location.Should().NotBeNull();
        create.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var learnerId = created.RootElement.GetProperty("id").GetGuid();
        created.RootElement.GetProperty("name").GetString().Should().Be("Alex Smith");
        created.RootElement.GetProperty("email").GetString().Should().Be("Alex@Example.com");

        using var get = await client.GetAsync($"/api/learners/{learnerId}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        using var fetched = JsonDocument.Parse(await get.Content.ReadAsStringAsync());
        fetched.RootElement.GetProperty("id").GetGuid().Should().Be(learnerId);

        using var update = await client.PutAsJsonAsync($"/api/learners/{learnerId}", new
        {
            name = "Alex Rivera",
            email = "alex@example.com"
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        using var updated = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        updated.RootElement.GetProperty("name").GetString().Should().Be("Alex Rivera");

        using var delete = await client.DeleteAsync($"/api/learners/{learnerId}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var missing = await client.GetAsync($"/api/learners/{learnerId}");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        missing.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task DeletingLearnerCascadesToCourses()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);
        var courseId = Guid.NewGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
            db.Courses.Add(new CourseRecord
            {
                Id = courseId,
                LearnerId = learnerId,
                Title = "Course to cascade",
                Status = "NotStarted",
                DueDate = new DateOnly(2025, 6, 30)
            });
            await db.SaveChangesAsync();
        }

        using var delete = await client.DeleteAsync($"/api/learners/{learnerId}");

        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var scopeAfterDelete = factory.Services.CreateScope();
        var afterDelete = scopeAfterDelete.ServiceProvider.GetRequiredService<TrackerDbContext>();
        (await afterDelete.Courses.AnyAsync(course => course.Id == courseId)).Should().BeFalse();
    }

    [Fact]
    public async Task RejectsInvalidAndDuplicateLearnerInputsAsProblemDetails()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client, "Alex", "alex@example.com");
        var otherLearnerId = await ApiTestHelpers.CreateLearnerAsync(client, "Sam", "sam@example.com");

        using var invalid = await client.PostAsJsonAsync("/api/learners", new
        {
            name = " ",
            email = "bad-email"
        });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        invalid.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var duplicate = await client.PostAsJsonAsync("/api/learners", new
        {
            name = "Another Alex",
            email = "  ALEX@EXAMPLE.COM  "
        });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        duplicate.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var updateConflict = await client.PutAsJsonAsync($"/api/learners/{otherLearnerId}", new
        {
            name = "Sam",
            email = "ALEX@example.com"
        });
        updateConflict.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        (await db.Learners.SingleAsync(learner => learner.Id == learnerId)).Email.Should().Be("alex@example.com");
        (await db.Learners.SingleAsync(learner => learner.Id == otherLearnerId)).Email.Should().Be("sam@example.com");
    }

    [Fact]
    public async Task ReturnsProblemDetailsForUnknownLearnerAndUnknownRoute()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var missingLearner = await client.GetAsync($"/api/learners/{Guid.NewGuid()}");
        using var unknownRoute = await client.GetAsync("/api/not-a-route");

        missingLearner.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknownRoute.StatusCode.Should().Be(HttpStatusCode.NotFound);
        missingLearner.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        unknownRoute.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        factory.LogProvider.Logs.Should().Contain(log =>
            log.Category == "HttpRequestFailures" &&
            log.Level == Microsoft.Extensions.Logging.LogLevel.Warning &&
            log.Properties.ContainsKey("StatusCode") &&
            Equals(log.Properties["StatusCode"], (int)HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task LogsDatabaseInitializationFailuresDuringStartup()
    {
        await using var factory = new ApiFactory { FailClockReads = true };

        async Task StartHostAsync()
        {
            using var client = factory.CreateClient();
            await client.GetAsync("/");
        }

        Func<Task> startHost = StartHostAsync;
        await startHost.Should().ThrowAsync<Exception>();
        factory.LogProvider.Logs.Should().Contain(log =>
            log.Category == "DatabaseInitialization" &&
            log.Level == Microsoft.Extensions.Logging.LogLevel.Error &&
            log.Message.Contains("Application database startup failed", StringComparison.Ordinal));
    }
}
