using LearningTracker.Api.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace LearningTracker.Api;

public static class CourseEndpoints
{
    public static void MapCourseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var courses = endpoints.MapGroup("/api/learners/{learnerId:guid}/courses").WithTags("Courses");

        courses.MapGet("", async Task<Results<Ok<IReadOnlyList<CourseResponse>>, ProblemHttpResult>> (
                Guid learnerId,
                ICourseApi api,
                CancellationToken cancellationToken) =>
            {
                var result = await api.ListAsync(learnerId, cancellationToken);
                return result is null
                    ? ProblemResponses.NotFound("The learner was not found.")
                    : TypedResults.Ok(result);
            })
            .WithName("listCourses")
            .WithSummary("List a learner's courses")
            .WithDescription("Returns all courses belonging to the learner.")
            .Produces<IReadOnlyList<CourseResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        courses.MapPost("", async Task<Results<Created<CourseResponse>, ProblemHttpResult>> (
                Guid learnerId,
                CourseInput input,
                ICourseApi api,
                CancellationToken cancellationToken) =>
            {
                var course = await api.CreateAsync(learnerId, input, cancellationToken);
                return course is null
                    ? ProblemResponses.NotFound("The learner was not found.")
                    : TypedResults.Created($"/api/learners/{learnerId}/courses/{course.Id}", course);
            })
            .WithName("createCourse")
            .WithSummary("Create a course for a learner")
            .WithDescription("Creates a course owned by the learner.")
            .Produces<CourseResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        courses.MapGet("/{courseId:guid}", async Task<Results<Ok<CourseResponse>, ProblemHttpResult>> (
                Guid learnerId,
                Guid courseId,
                ICourseApi api,
                CancellationToken cancellationToken) =>
            {
                var course = await api.GetAsync(learnerId, courseId, cancellationToken);
                return course is null
                    ? ProblemResponses.NotFound("The course was not found for this learner.")
                    : TypedResults.Ok(course);
            })
            .WithName("getCourse")
            .WithSummary("Retrieve a learner's course")
            .WithDescription("Returns the course only when it belongs to the supplied learner.")
            .Produces<CourseResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        courses.MapPut("/{courseId:guid}", async Task<Results<Ok<CourseResponse>, ProblemHttpResult>> (
                Guid learnerId,
                Guid courseId,
                CourseInput input,
                ICourseApi api,
                CancellationToken cancellationToken) =>
            {
                var course = await api.UpdateAsync(learnerId, courseId, input, cancellationToken);
                return course is null
                    ? ProblemResponses.NotFound("The course was not found for this learner.")
                    : TypedResults.Ok(course);
            })
            .WithName("updateCourse")
            .WithSummary("Replace a course's title, status, and due date")
            .WithDescription("Updates an owned course without changing its learner.")
            .Produces<CourseResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        courses.MapDelete("/{courseId:guid}", async Task<Results<NoContent, ProblemHttpResult>> (
                Guid learnerId,
                Guid courseId,
                ICourseApi api,
                CancellationToken cancellationToken) =>
            {
                return await api.DeleteAsync(learnerId, courseId, cancellationToken)
                    ? TypedResults.NoContent()
                    : ProblemResponses.NotFound("The course was not found for this learner.");
            })
            .WithName("deleteCourse")
            .WithSummary("Delete a course")
            .WithDescription("Deletes a course only when it belongs to the supplied learner.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
