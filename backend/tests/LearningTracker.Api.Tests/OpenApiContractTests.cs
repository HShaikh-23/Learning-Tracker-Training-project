using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace LearningTracker.Api.Tests;

public class OpenApiContractTests
{
    [Theory]
    [InlineData("/learners", "get", "listLearners", "200")]
    [InlineData("/learners", "post", "createLearner", "201", "400", "409")]
    [InlineData("/learners/{learnerId}", "get", "getLearner", "200", "404")]
    [InlineData("/learners/{learnerId}", "put", "updateLearner", "200", "400", "404", "409")]
    [InlineData("/learners/{learnerId}", "delete", "deleteLearner", "204", "404")]
    [InlineData("/learners/{learnerId}/courses", "get", "listCourses", "200", "404")]
    [InlineData("/learners/{learnerId}/courses", "post", "createCourse", "201", "400", "404")]
    [InlineData("/learners/{learnerId}/courses/{courseId}", "get", "getCourse", "200", "404")]
    [InlineData("/learners/{learnerId}/courses/{courseId}", "put", "updateCourse", "200", "400", "404")]
    [InlineData("/learners/{learnerId}/courses/{courseId}", "delete", "deleteCourse", "204", "404")]
    [InlineData("/learners/{learnerId}/summary", "get", "getLearnerSummary", "200", "404")]
    public async Task GeneratedOpenApiDocumentsContractOperation(
        string contractPath,
        string method,
        string operationId,
        params string[] responseCodes)
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        var implementationPath = paths.TryGetProperty(contractPath, out _)
            ? contractPath
            : $"/api{contractPath}";
        var operation = paths.GetProperty(implementationPath).GetProperty(method);
        operation.GetProperty("operationId").GetString().Should().Be(operationId);
        var responses = operation.GetProperty("responses");
        foreach (var responseCode in responseCodes)
        {
            responses.TryGetProperty(responseCode, out _).Should().BeTrue(
                $"operation {operationId} should document HTTP {responseCode}");
        }
    }

    [Fact]
    public async Task GeneratedOpenApiDocumentsContractInputSchemas()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        var learnerInput = schemas.GetProperty("LearnerInput");
        var courseInput = schemas.GetProperty("CourseInput");

        learnerInput.GetProperty("required").EnumerateArray()
            .Select(value => value.GetString())
            .Should().BeEquivalentTo("name", "email");
        learnerInput.GetProperty("additionalProperties").GetBoolean().Should().BeFalse();
        learnerInput.GetProperty("properties").GetProperty("email").GetProperty("format")
            .GetString().Should().Be("email");
        courseInput.GetProperty("required").EnumerateArray()
            .Select(value => value.GetString())
            .Should().BeEquivalentTo("title", "status", "dueDate");
        courseInput.GetProperty("additionalProperties").GetBoolean().Should().BeFalse();
        courseInput.GetProperty("properties").GetProperty("status").GetProperty("enum")
            .EnumerateArray()
            .Select(value => value.GetString())
            .Should().BeEquivalentTo("NotStarted", "InProgress", "Completed");
        courseInput.GetProperty("properties").GetProperty("dueDate").GetProperty("format")
            .GetString().Should().Be("date");
    }
}
