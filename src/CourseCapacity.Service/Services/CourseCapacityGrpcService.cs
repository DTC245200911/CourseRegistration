using CourseCapacity.Service.Data;
using CourseCapacity.Service.Models;
using CourseRegistration.Contracts.Grpc;
using Grpc.Core;
using Microsoft.Data.Sqlite;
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

    public override async Task<RegistrationReply> RegisterStudent(
        RegisterStudentRequest request,
        ServerCallContext context)
    {
        if (request.CourseSectionId <= 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Course section id must be greater than zero."));
        }

        var studentCode = request.StudentCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(studentCode) || studentCode.Length > 30)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Student code must contain between 1 and 30 characters."));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(context.CancellationToken);
        var isDuplicate = await dbContext.CourseSectionRegistrations
            .AnyAsync(
                item => item.CourseSectionId == request.CourseSectionId && item.StudentCode == studentCode,
                context.CancellationToken);
        if (isDuplicate)
        {
            throw new RpcException(new Status(StatusCode.AlreadyExists, "Student is already registered in this course section."));
        }

        var updatedSections = await dbContext.CourseSections
            .Where(course => course.Id == request.CourseSectionId && course.EnrolledCount < course.Capacity)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(course => course.EnrolledCount, course => course.EnrolledCount + 1),
                context.CancellationToken);

        if (updatedSections == 0)
        {
            var sectionExists = await dbContext.CourseSections
                .AnyAsync(course => course.Id == request.CourseSectionId, context.CancellationToken);
            if (!sectionExists)
            {
                throw new RpcException(new Status(StatusCode.NotFound, "Course section was not found."));
            }

            throw new RpcException(new Status(StatusCode.ResourceExhausted, "Course section has no available seats."));
        }

        var registration = new CourseSectionRegistration
        {
            CourseSectionId = request.CourseSectionId,
            StudentCode = studentCode
        };
        dbContext.CourseSectionRegistrations.Add(registration);
        try
        {
            await dbContext.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            throw new RpcException(new Status(
                StatusCode.AlreadyExists,
                "Student is already registered in this course section."));
        }

        await transaction.CommitAsync(context.CancellationToken);

        return ToGrpcReply(registration);
    }

    public override async Task<RegistrationReply> GetRegistration(
        GetRegistrationRequest request,
        ServerCallContext context)
    {
        if (request.Id <= 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Registration id must be greater than zero."));
        }

        var registration = await dbContext.CourseSectionRegistrations
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == request.Id, context.CancellationToken);
        if (registration is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Registration was not found."));
        }

        return ToGrpcReply(registration);
    }

    public override async Task<RegistrationReply> CancelRegistration(
        CancelRegistrationRequest request,
        ServerCallContext context)
    {
        if (request.Id <= 0)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Registration id must be greater than zero."));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(context.CancellationToken);
        var registration = await dbContext.CourseSectionRegistrations
            .SingleOrDefaultAsync(item => item.Id == request.Id, context.CancellationToken);
        if (registration is null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, "Registration was not found."));
        }

        var updatedSections = await dbContext.CourseSections
            .Where(course => course.Id == registration.CourseSectionId && course.EnrolledCount > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(course => course.EnrolledCount, course => course.EnrolledCount - 1),
                context.CancellationToken);
        if (updatedSections == 0)
        {
            throw new RpcException(new Status(StatusCode.Internal, "Registration count is inconsistent with course capacity data."));
        }

        dbContext.CourseSectionRegistrations.Remove(registration);
        await dbContext.SaveChangesAsync(context.CancellationToken);
        await transaction.CommitAsync(context.CancellationToken);

        return ToGrpcReply(registration);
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

    private static RegistrationReply ToGrpcReply(CourseSectionRegistration registration) =>
        new()
        {
            Id = registration.Id,
            CourseSectionId = registration.CourseSectionId,
            StudentCode = registration.StudentCode
        };
}
