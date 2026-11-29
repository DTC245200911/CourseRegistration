using Registration.Api.Dtos;

namespace Registration.Api.Clients;

public interface ICourseCatalogClient
{
    Task<IReadOnlyList<CourseResponse>> ListCoursesAsync(CancellationToken cancellationToken);

    Task<CourseResponse> GetCourseAsync(int id, CancellationToken cancellationToken);
}
