using CourseCapacity.Service.Data;
using CourseCapacity.Service.Models;
using CourseRegistration.Contracts.Grpc;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using GrpcCourseCapacity = CourseRegistration.Contracts.Grpc.CourseCapacity;

namespace CourseCapacity.Service.Services;

public sealed class CourseCapacityGrpcService(CourseCapacityDbContext dbContext)
    : GrpcCourseCapacity.CourseCapacityBase
{
    public override async Task<ListCoursesReply> ListCourses(
        ListCoursesRequest request,
        ServerCallContext context)
    {
        var sections = await dbContext.CourseSections
            .AsNoTracking()
            .OrderBy(course => course.CourseCode)
            .ThenBy(course => course.SectionCode)
            .ToListAsync(context.CancellationToken);

        var reply = new ListCoursesReply();
        reply.Courses.AddRange(sections.Select(ToGrpcReply));
        return reply;
    }

    public override async Task<CourseReply> GetCourse(
        GetCourseRequest request,
        ServerCallContext context)
    {
        if (request.Id <= 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Course id must be greater than zero."));
        }

        var section = await dbContext.CourseSections
            .AsNoTracking()
            .SingleOrDefaultAsync(course => course.Id == request.Id, context.CancellationToken);

        if (section is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Course section was not found."));
        }

        return ToGrpcReply(section);
    }

    private static CourseReply ToGrpcReply(CourseSection section) =>
        new()
        {
            Id = section.Id,
            SectionCode = section.SectionCode,
            CourseCode = section.CourseCode,
            CourseName = section.CourseName,
            Credits = section.Credits,
            Lecturer = section.Lecturer,
            Semester = section.Semester,
            Capacity = section.Capacity,
            EnrolledCount = section.EnrolledCount,
            AvailableSeats = section.AvailableSeats
        };
}
