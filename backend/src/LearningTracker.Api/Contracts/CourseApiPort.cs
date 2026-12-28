namespace LearningTracker.Api.Contracts;

public interface ICourseApi
{
    Task<IReadOnlyList<CourseResponse>?> ListAsync(Guid learnerId, CancellationToken cancellationToken);
    Task<CourseResponse?> GetAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken);
    Task<CourseResponse?> CreateAsync(Guid learnerId, CourseInput input, CancellationToken cancellationToken);
    Task<CourseResponse?> UpdateAsync(Guid learnerId, Guid courseId, CourseInput input, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid learnerId, Guid courseId, CancellationToken cancellationToken);
}
