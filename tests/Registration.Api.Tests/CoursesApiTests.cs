using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Registration.Api.Clients;
using Registration.Api.Dtos;

namespace Registration.Api.Tests;

public sealed class CoursesApiTests : IAsyncLifetime
{
    private readonly FakeCourseCatalogClient _courseCatalogClient = new();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<ICourseCatalogClient>();
                    services.AddSingleton<ICourseCatalogClient>(_courseCatalogClient);
                }));
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task GetCourses_ReturnsCourseArrayWithCamelCaseJson()
    {
        _courseCatalogClient.Courses = [CreateCourse()];

        using var response = await _client.GetAsync("/courses");
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var course = document.RootElement[0];

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("INT1001-01", course.GetProperty("sectionCode").GetString());
        Assert.Equal(15, course.GetProperty("availableSeats").GetInt32());
    }

    [Fact]
    public async Task GetCourses_WhenEmpty_ReturnsEmptyArray()
    {
        _courseCatalogClient.Courses = [];

        using var response = await _client.GetAsync("/courses");
        var courses = await response.Content.ReadFromJsonAsync<CourseResponse[]>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(courses);
        Assert.Empty(courses);
    }

    [Fact]
    public async Task GetCourse_ReturnsCourse()
    {
        _courseCatalogClient.Course = CreateCourse();

        using var response = await _client.GetAsync("/courses/1");
        var course = await response.Content.ReadFromJsonAsync<CourseResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(CreateCourse(), course);
    }

    [Fact]
    public async Task Register_ReturnsCreatedRegistrationAndLocation()
    {
        var request = new CreateRegistrationRequest
        {
            CourseSectionId = 1,
            StudentCode = "SV001"
        };
        var registration = new RegistrationResponse(7, 1, "SV001");
        _courseCatalogClient.Registration = registration;

        using var response = await _client.PostAsJsonAsync("/registrations", request);
        var body = await response.Content.ReadFromJsonAsync<RegistrationResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/registrations/7", response.Headers.Location?.OriginalString);
        Assert.Equal(registration, body);
    }

    [Fact]
    public async Task Register_WhenCourseSectionIdIsInvalid_ReturnsBadRequest()
    {
        var request = new CreateRegistrationRequest
        {
            CourseSectionId = 0,
            StudentCode = "SV001"
        };

        using var response = await _client.PostAsJsonAsync("/registrations", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_WhenSectionIsFull_ReturnsConflictProblemDetails()
    {
        _courseCatalogClient.Failure = new RpcException(
            new Status(StatusCode.ResourceExhausted, "section is full"));

        using var response = await _client.PostAsJsonAsync(
            "/registrations",
            new CreateRegistrationRequest
            {
                CourseSectionId = 1,
                StudentCode = "SV001"
            });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("section is full", body);
    }

    [Fact]
    public async Task Register_WhenStudentIsAlreadyRegistered_ReturnsConflictProblemDetails()
    {
        _courseCatalogClient.Failure = new RpcException(
            new Status(StatusCode.AlreadyExists, "duplicate registration"));

        using var response = await _client.PostAsJsonAsync(
            "/registrations",
            new CreateRegistrationRequest
            {
                CourseSectionId = 1,
                StudentCode = "SV001"
            });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("duplicate registration", body);
    }

    [Fact]
    public async Task GetRegistration_ReturnsRegistration()
    {
        var registration = new RegistrationResponse(7, 1, "SV001");
        _courseCatalogClient.Registration = registration;

        using var response = await _client.GetAsync("/registrations/7");
        var body = await response.Content.ReadFromJsonAsync<RegistrationResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(registration, body);
    }

    [Fact]
    public async Task CancelRegistration_ReturnsNoContent()
    {
        using var response = await _client.DeleteAsync("/registrations/7");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(_courseCatalogClient.CancelRegistrationCalled);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/swagger")]
    [InlineData("/openapi/v1.json")]
    public async Task SwaggerAndOpenApiEndpoints_AreNotExposed(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetCourse_PassesNonPositiveIdsToGrpcAndReturnsBadRequest(int id)
    {
        _courseCatalogClient.Failure = new RpcException(
            new Status(StatusCode.InvalidArgument, "invalid identifier"));

        using var response = await _client.GetAsync($"/courses/{id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData(StatusCode.InvalidArgument, HttpStatusCode.BadRequest)]
    [InlineData(StatusCode.NotFound, HttpStatusCode.NotFound)]
    [InlineData(StatusCode.Internal, HttpStatusCode.BadGateway)]
    [InlineData(StatusCode.Unavailable, HttpStatusCode.ServiceUnavailable)]
    [InlineData(StatusCode.DeadlineExceeded, HttpStatusCode.GatewayTimeout)]
    public async Task GetCourse_MapsGrpcFailuresToProblemDetails(
        StatusCode grpcStatus,
        HttpStatusCode expectedStatus)
    {
        _courseCatalogClient.Failure = new RpcException(new Status(grpcStatus, "internal detail"));

        using var response = await _client.GetAsync("/courses/1");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("internal detail", body);

        using var document = JsonDocument.Parse(body);
        Assert.Equal((int)expectedStatus, document.RootElement.GetProperty("status").GetInt32());
    }

    private static CourseResponse CreateCourse() =>
        new(1, "INT1001-01", "INT1001", "Nhập môn lập trình", 3, "Giảng viên giả A", "2026-2027-1", 40, 25, 15);

    private static RegistrationResponse CreateRegistration() =>
        new(7, 1, "SV001");

    private sealed class FakeCourseCatalogClient : ICourseCatalogClient
    {
        public IReadOnlyList<CourseResponse> Courses { get; set; } = [];

        public CourseResponse Course { get; set; } = CreateCourse();

        public RegistrationResponse Registration { get; set; } = CreateRegistration();

        public bool CancelRegistrationCalled { get; private set; }

        public RpcException? Failure { get; set; }

        public Task<IReadOnlyList<CourseResponse>> ListCoursesAsync(CancellationToken cancellationToken) =>
            Failure is null
                ? Task.FromResult(Courses)
                : Task.FromException<IReadOnlyList<CourseResponse>>(Failure);

        public Task<CourseResponse> GetCourseAsync(int id, CancellationToken cancellationToken) =>
            Failure is null
                ? Task.FromResult(Course)
                : Task.FromException<CourseResponse>(Failure);

        public Task<RegistrationResponse> RegisterAsync(
            CreateRegistrationRequest request,
            CancellationToken cancellationToken) =>
            Failure is null
                ? Task.FromResult(Registration)
                : Task.FromException<RegistrationResponse>(Failure);

        public Task<RegistrationResponse> GetRegistrationAsync(int id, CancellationToken cancellationToken) =>
            Failure is null
                ? Task.FromResult(Registration)
                : Task.FromException<RegistrationResponse>(Failure);

        public Task CancelRegistrationAsync(int id, CancellationToken cancellationToken)
        {
            if (Failure is not null)
            {
                return Task.FromException(Failure);
            }

            CancelRegistrationCalled = true;
            return Task.CompletedTask;
        }
    }
}
