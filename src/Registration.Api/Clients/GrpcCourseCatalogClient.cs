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

    private DateTime GetDeadline() => DateTime.UtcNow.AddSeconds(_options.DeadlineSeconds);

    private void LogRpcFailure(RpcException exception, string rpcName)
    {
        if (exception.StatusCode is StatusCode.InvalidArgument or StatusCode.NotFound)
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
}
