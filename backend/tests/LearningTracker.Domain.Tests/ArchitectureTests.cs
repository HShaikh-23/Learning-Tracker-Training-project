using System.Xml.Linq;
using FluentAssertions;

namespace LearningTracker.Domain.Tests;

public class ArchitectureTests
{
    private static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Api"];

    [Fact]
    public void DomainDoesNotReferenceOtherProjects()
    {
        var project = ReadProject("Domain");

        project.Descendants("ProjectReference").Should().BeEmpty();
    }

    [Theory]
    [InlineData("Domain")]
    [InlineData("Application")]
    [InlineData("Infrastructure")]
    [InlineData("Api")]
    public void LayersDoNotReferenceEachOther(string layer)
    {
        var references = ProjectReferences(ReadProject(layer));

        references.Should().NotContain(name => Layers.Contains(name));
    }

    [Fact]
    public void DomainDoesNotReferenceApplicationFrameworks()
    {
        var project = ReadProject("Domain");

        project.Root!.Attribute("Sdk")!.Value.Should().Be("Microsoft.NET.Sdk");
        project.Descendants("FrameworkReference").Should().BeEmpty();
        project.Descendants("PackageReference")
            .Select(reference => (string?)reference.Attribute("Include"))
            .Should().NotContain(name => name != null &&
                (name.StartsWith("Microsoft.AspNetCore.", StringComparison.OrdinalIgnoreCase) ||
                 name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void HostComposesAllFourLayers()
    {
        ProjectReferences(ReadProject("Host")).Should().BeEquivalentTo(Layers);
    }

    private static string[] ProjectReferences(XDocument project) =>
        project.Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension((string)reference.Attribute("Include")!))
            .Select(name => name.Replace("LearningTracker.", "", StringComparison.Ordinal))
            .ToArray();

    private static XDocument ReadProject(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LearningTracker.sln")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException("LearningTracker.sln was not found.");
        }

        return XDocument.Load(Path.Combine(
            directory.FullName, "src", $"LearningTracker.{name}", $"LearningTracker.{name}.csproj"));
    }
}
