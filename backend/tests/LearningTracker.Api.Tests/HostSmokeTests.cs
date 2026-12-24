using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace LearningTracker.Api.Tests;

public class HostSmokeTests
{
    [Fact]
    public async Task HostStartsWithoutExposingPlaceholderEndpoint()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
