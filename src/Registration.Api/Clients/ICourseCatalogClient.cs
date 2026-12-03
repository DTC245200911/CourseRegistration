using Registration.Api.Dtos;

namespace Registration.Api.Clients;

public interface ICourseCatalogClient
{
    Task<IReadOnlyList<CourseResponse>> ListCoursesAsync(CancellationToken cancellationToken);

    Task<CourseResponse> GetCourseAsync(int id, CancellationToken cancellationToken);

    Task<RegistrationResponse> RegisterAsync(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken);

    Task<RegistrationResponse> GetRegistrationAsync(int id, CancellationToken cancellationToken);

    Task CancelRegistrationAsync(int id, CancellationToken cancellationToken);
}
