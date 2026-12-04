using CourseRegistration.Contracts.Grpc;
using Grpc.Core;
using Microsoft.Extensions.Options;
using Registration.Api.Dtos;
using GrpcCourseCapacity = CourseRegistration.Contracts.Grpc.CourseCapacity;

namespace Registration.Api.Clients;

public sealed class GrpcCourseCatalogClient(
    GrpcCourseCapacity.CourseCapacityClient grpcClient,
    IOptions<CourseCatalogGrpcOptions> options,
    ILogger<GrpcCourseCatalogClient> logger) : ICourseCatalogClient
{
    private readonly CourseCatalogGrpcOptions _options = options.Value;

    public async Task<IReadOnlyList<CourseResponse>> ListCoursesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var reply = await grpcClient.ListCoursesAsync(
                new ListCoursesRequest(),
                deadline: GetDeadline(),
                cancellationToken: cancellationToken);

            return reply.Courses.Select(Map).ToArray();
        }
        catch (RpcException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRpcFailure(exception, "ListCourses");
            throw;
        }
    }

    public async Task<CourseResponse> GetCourseAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var reply = await grpcClient.GetCourseAsync(
                new GetCourseRequest { Id = id },
                deadline: GetDeadline(),
                cancellationToken: cancellationToken);

            return Map(reply);
        }
        catch (RpcException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRpcFailure(exception, "GetCourse");
            throw;
        }
    }

    public async Task<RegistrationResponse> RegisterAsync(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var reply = await grpcClient.RegisterStudentAsync(
                new RegisterStudentRequest
                {
                    CourseSectionId = request.CourseSectionId,
                    StudentCode = request.StudentCode
                },
                deadline: GetDeadline(),
                cancellationToken: cancellationToken);

            return Map(reply);
        }
        catch (RpcException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRpcFailure(exception, "RegisterStudent");
            throw;
        }
    }

    public async Task<RegistrationResponse> GetRegistrationAsync(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var reply = await grpcClient.GetRegistrationAsync(
                new GetRegistrationRequest { Id = id },
                deadline: GetDeadline(),
                cancellationToken: cancellationToken);

            return Map(reply);
        }
        catch (RpcException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRpcFailure(exception, "GetRegistration");
            throw;
        }
    }

    public async Task CancelRegistrationAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            await grpcClient.CancelRegistrationAsync(
                new CancelRegistrationRequest { Id = id },
                deadline: GetDeadline(),
                cancellationToken: cancellationToken);
        }
        catch (RpcException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogRpcFailure(exception, "CancelRegistration");
            throw;
        }
    }

    private DateTime GetDeadline() => DateTime.UtcNow.AddSeconds(_options.DeadlineSeconds);

    private void LogRpcFailure(RpcException exception, string rpcName)
    {
        if (exception.StatusCode is StatusCode.InvalidArgument
            or StatusCode.NotFound
            or StatusCode.AlreadyExists
            or StatusCode.ResourceExhausted)
        {
            logger.LogWarning(
                exception,
                "Course Capacity RPC {RpcName} failed with gRPC status {GrpcStatus}.",
                rpcName,
                exception.StatusCode);
            return;
        }

        logger.LogError(
            exception,
            "Course Capacity RPC {RpcName} failed with gRPC status {GrpcStatus}.",
            rpcName,
            exception.StatusCode);
    }

    private static CourseResponse Map(CourseReply course) =>
        new(
            course.Id,
            course.SectionCode,
            course.CourseCode,
            course.CourseName,
            course.Credits,
            course.Lecturer,
            course.Semester,
            course.Capacity,
            course.EnrolledCount,
            course.AvailableSeats);

    private static RegistrationResponse Map(RegistrationReply registration) =>
        new(
            registration.Id,
            registration.CourseSectionId,
            registration.StudentCode);
}
