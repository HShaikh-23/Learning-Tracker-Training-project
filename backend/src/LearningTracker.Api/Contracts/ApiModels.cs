using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace LearningTracker.Api.Contracts;

/// <summary>Input used to create or replace a learner.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LearnerInput
{
    /// <summary>The learner's display name.</summary>
    [Required, MinLength(1)]
    public required string Name { get; init; }

    /// <summary>The learner's email address.</summary>
    [Required, MinLength(1), DataType(DataType.EmailAddress)]
    public required string Email { get; init; }
}

/// <summary>A learner returned by the API.</summary>
public sealed record LearnerResponse(Guid Id, string Name, string Email);

/// <summary>Input used to create or replace a course.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CourseInput
{
    /// <summary>The course title.</summary>
    [Required, MinLength(1)]
    public required string Title { get; init; }

    /// <summary>The current course status.</summary>
    [Required, AllowedValues("NotStarted", "InProgress", "Completed")]
    public required string Status { get; init; }

    /// <summary>The course's UTC calendar due date.</summary>
    [Required]
    public required DateOnly DueDate { get; init; }
}

/// <summary>A course returned by the API.</summary>
public sealed record CourseResponse(Guid Id, Guid LearnerId, string Title, string Status, DateOnly DueDate);

/// <summary>A learner's calculated course progress.</summary>
public sealed record LearnerSummaryResponse(Guid LearnerId, int PercentComplete, int OverdueCount);
