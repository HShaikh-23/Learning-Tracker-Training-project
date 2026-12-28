using System.Net.Http.Json;
using System.Text.Json;

namespace LearningTracker.Api.Tests;

internal static class ApiTestHelpers
{
    public static async Task<Guid> CreateLearnerAsync(
        HttpClient client,
        string name = "Alex",
        string email = "alex@example.com")
    {
        using var response = await client.PostAsJsonAsync("/api/learners", new { name, email });
        response.EnsureSuccessStatusCode();
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return payload.RootElement.GetProperty("id").GetGuid();
    }

    public static Task<HttpResponseMessage> CreateCourseAsync(
        HttpClient client,
        Guid learnerId,
        string title,
        string status = "NotStarted",
        string dueDate = "2025-06-30") =>
        client.PostAsJsonAsync($"/api/learners/{learnerId}/courses", new { title, status, dueDate });
}
