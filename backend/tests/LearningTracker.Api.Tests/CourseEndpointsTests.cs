using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using LearningTracker.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LearningTracker.Api.Tests;

public class CourseEndpointsTests
{
    [Fact]
    public async Task ListsCreatesGetsUpdatesAndDeletesCourseWithDateOnlyPayloads()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);

        using var emptyList = await client.GetAsync($"/api/learners/{learnerId}/courses");
        emptyList.StatusCode.Should().Be(HttpStatusCode.OK);
        (await emptyList.Content.ReadFromJsonAsync<JsonElement[]>()).Should().BeEmpty();

        using var create = await ApiTestHelpers.CreateCourseAsync(client, learnerId, "Original title");
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        create.Headers.Location.Should().NotBeNull();
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var courseId = created.RootElement.GetProperty("id").GetGuid();
        created.RootElement.GetProperty("dueDate").GetString().Should().Be("2025-06-30");
        created.RootElement.GetProperty("status").GetString().Should().Be("NotStarted");

        using var get = await client.GetAsync($"/api/learners/{learnerId}/courses/{courseId}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);

        using var update = await client.PutAsJsonAsync(
            $"/api/learners/{learnerId}/courses/{courseId}",
            new { title = "Updated title", status = "Completed", dueDate = "2025-07-01" });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        using var updated = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        updated.RootElement.GetProperty("title").GetString().Should().Be("Updated title");
        updated.RootElement.GetProperty("status").GetString().Should().Be("Completed");
        updated.RootElement.GetProperty("dueDate").GetString().Should().Be("2025-07-01");

        using var delete = await client.DeleteAsync($"/api/learners/{learnerId}/courses/{courseId}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var missing = await client.GetAsync($"/api/learners/{learnerId}/courses/{courseId}");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeletingCourseRemovesItFromListAndRecalculatesSummary()
    {
        await using var factory = new ApiFactory(new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);
        using var completedOne = await ApiTestHelpers.CreateCourseAsync(
            client,
            learnerId,
            "Completed one",
            "Completed",
            "2025-06-16");
        using var completedTwo = await ApiTestHelpers.CreateCourseAsync(
            client,
            learnerId,
            "Completed two",
            "Completed",
            "2025-06-16");
        using var courseToDelete = await ApiTestHelpers.CreateCourseAsync(
            client,
            learnerId,
            "Course to remove",
            "InProgress",
            "2025-06-16");
        using var remainingCourse = await ApiTestHelpers.CreateCourseAsync(
            client,
            learnerId,
            "Remaining course",
            "NotStarted",
            "2025-06-16");
        completedOne.StatusCode.Should().Be(HttpStatusCode.Created);
        completedTwo.StatusCode.Should().Be(HttpStatusCode.Created);
        courseToDelete.StatusCode.Should().Be(HttpStatusCode.Created);
        remainingCourse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var created = JsonDocument.Parse(await courseToDelete.Content.ReadAsStringAsync());
        var courseId = created.RootElement.GetProperty("id").GetGuid();

        using var beforeDeleteSummary = await client.GetAsync($"/api/learners/{learnerId}/summary");
        using var beforeDeleteDocument = JsonDocument.Parse(await beforeDeleteSummary.Content.ReadAsStringAsync());
        beforeDeleteDocument.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(50);

        using var delete = await client.DeleteAsync($"/api/learners/{learnerId}/courses/{courseId}");
        using var list = await client.GetAsync($"/api/learners/{learnerId}/courses");
        using var afterDeleteSummary = await client.GetAsync($"/api/learners/{learnerId}/summary");

        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var courses = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        courses.RootElement.GetArrayLength().Should().Be(3);
        courses.RootElement.EnumerateArray()
            .Should().NotContain(course => course.GetProperty("id").GetGuid() == courseId);
        using var afterDeleteDocument = JsonDocument.Parse(await afterDeleteSummary.Content.ReadAsStringAsync());
        afterDeleteDocument.RootElement.GetProperty("percentComplete").GetInt32().Should().Be(67);
        afterDeleteDocument.RootElement.GetProperty("overdueCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task RejectsInvalidCourseInputAndUnknownLearners()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);

        using var invalid = await client.PostAsJsonAsync($"/api/learners/{learnerId}/courses", new
        {
            title = " ",
            status = "InProgress",
            dueDate = "not-a-date"
        });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        invalid.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var invalidStatus = await client.PostAsJsonAsync($"/api/learners/{learnerId}/courses", new
        {
            title = "Course",
            status = "inprogress",
            dueDate = "2025-06-30"
        });
        invalidStatus.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var unknownLearnerId = Guid.NewGuid();
        using var list = await client.GetAsync($"/api/learners/{unknownLearnerId}/courses");
        using var create = await client.PostAsJsonAsync($"/api/learners/{unknownLearnerId}/courses", new
        {
            title = "Course",
            status = "NotStarted",
            dueDate = "2025-06-30"
        });
        list.StatusCode.Should().Be(HttpStatusCode.NotFound);
        create.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task HidesCoursesFromOtherLearnersForGetUpdateAndDelete()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var ownerId = await ApiTestHelpers.CreateLearnerAsync(client, "Owner", "owner@example.com");
        var otherId = await ApiTestHelpers.CreateLearnerAsync(client, "Other", "other@example.com");
        using var create = await ApiTestHelpers.CreateCourseAsync(client, ownerId, "Private course");
        using var document = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var courseId = document.RootElement.GetProperty("id").GetGuid();

        using var get = await client.GetAsync($"/api/learners/{otherId}/courses/{courseId}");
        using var update = await client.PutAsJsonAsync(
            $"/api/learners/{otherId}/courses/{courseId}",
            new { title = "Attempted move", status = "Completed", dueDate = "2025-07-01" });
        using var delete = await client.DeleteAsync($"/api/learners/{otherId}/courses/{courseId}");

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        update.StatusCode.Should().Be(HttpStatusCode.NotFound);
        delete.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var ownerCourse = await client.GetAsync($"/api/learners/{ownerId}/courses/{courseId}");
        ownerCourse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        (await db.Courses.SingleAsync(course => course.Id == courseId)).LearnerId.Should().Be(ownerId);
    }

    [Fact]
    public async Task ReturnsProblemDetailsForUnknownCourse()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        await factory.ClearDataAsync();
        var learnerId = await ApiTestHelpers.CreateLearnerAsync(client);

        using var response = await client.GetAsync($"/api/learners/{learnerId}/courses/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }
}
