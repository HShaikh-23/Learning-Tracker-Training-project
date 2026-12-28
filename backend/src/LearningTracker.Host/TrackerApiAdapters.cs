using LearningTracker.Api.Contracts;
using LearningTracker.Application;
using LearningTracker.Application.Abstractions;

namespace LearningTracker.Host;

public sealed class LearnerApiAdapter(LearnerService service) : ILearnerApi
{
    public async Task<IReadOnlyList<LearnerResponse>> ListAsync(CancellationToken cancellationToken) =>
        (await service.ListAsync(cancellationToken)).Select(ToResponse).ToArray();

    public async Task<LearnerResponse?> GetAsync(Guid learnerId, CancellationToken cancellationToken)
    {
        var learner = await service.GetAsync(learnerId, cancellationToken);
        return learner is null ? null : ToResponse(learner);
    }

    public async Task<LearnerResponse> CreateAsync(LearnerInput input, CancellationToken cancellationToken)
    {
        try
        {
            return ToResponse(await service.CreateAsync(input.Name, input.Email, cancellationToken));
        }
        catch (DuplicateEmailException)
        {
            throw new ApiProblemException(
                StatusCodes.Status409Conflict,
                "Conflict",
                "A learner with this email address already exists.");
        }
    }

    public async Task<LearnerResponse?> UpdateAsync(
        Guid learnerId,
        LearnerInput input,
        CancellationToken cancellationToken)
    {
        try
        {
            var learner = await service.UpdateAsync(learnerId, input.Name, input.Email, cancellationToken);
            return learner is null ? null : ToResponse(learner);
        }
        catch (DuplicateEmailException)
        {
            throw new ApiProblemException(
                StatusCodes.Status409Conflict,
                "Conflict",
                "A learner with this email address already exists.");
        }
    }

    public Task<bool> DeleteAsync(Guid learnerId, CancellationToken cancellationToken) =>
        service.DeleteAsync(learnerId, cancellationToken);

    private static LearnerResponse ToResponse(LearnerData learner) =>
        new(learner.Id, learner.Name, learner.Email);
}

public sealed class CourseApiAdapter(CourseService service) : ICourseApi
{
    public async Task<IReadOnlyList<CourseResponse>?> ListAsync(Guid learnerId, CancellationToken cancellationToken)
    {
        var courses = await service.ListAsync(learnerId, cancellationToken);
        return courses?.Select(ToResponse).ToArray();
    }

    public async Task<CourseResponse?> GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken)
    {
        var course = await service.GetAsync(learnerId, courseId, cancellationToken);
        return course is null ? null : ToResponse(course);
    }

    public async Task<CourseResponse?> CreateAsync(
        Guid learnerId,
        CourseInput input,
        CancellationToken cancellationToken)
    {
        var course = await service.CreateAsync(
            learnerId,
            input.Title,
            input.Status,
            input.DueDate,
            cancellationToken);
        return course is null ? null : ToResponse(course);
    }

    public async Task<CourseResponse?> UpdateAsync(
        Guid learnerId,
        Guid courseId,
        CourseInput input,
        CancellationToken cancellationToken)
    {
        var course = await service.UpdateAsync(
            learnerId,
            courseId,
            input.Title,
            input.Status,
            input.DueDate,
            cancellationToken);
        return course is null ? null : ToResponse(course);
    }

    public Task<bool> DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken) =>
        service.DeleteAsync(learnerId, courseId, cancellationToken);

    private static CourseResponse ToResponse(CourseData course) =>
        new(course.Id, course.LearnerId, course.Title, course.Status, course.DueDate);
}

public sealed class SummaryApiAdapter(SummaryService service) : ISummaryApi
{
    public async Task<LearnerSummaryResponse?> GetAsync(Guid learnerId, CancellationToken cancellationToken)
    {
        var summary = await service.GetAsync(learnerId, cancellationToken);
        return summary is null
            ? null
            : new LearnerSummaryResponse(summary.LearnerId, summary.PercentComplete, summary.OverdueCount);
    }
}
