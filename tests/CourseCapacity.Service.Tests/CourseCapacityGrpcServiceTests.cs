using CourseCapacity.Service.Data;
using CourseCapacity.Service.Models;
using CourseCapacity.Service.Services;
using CourseRegistration.Contracts.Grpc;
using Grpc.Core;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CourseCapacity.Service.Tests;

public sealed class CourseCapacityGrpcServiceTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private CourseCapacityDbContext _dbContext = null!;
    private CourseCapacityGrpcService _service = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<CourseCapacityDbContext>()
            .UseSqlite(_connection)
            .Options;
        _dbContext = new CourseCapacityDbContext(options);
        await _dbContext.Database.MigrateAsync();
        _service = new CourseCapacityGrpcService(_dbContext);
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task ListCourses_ReturnsAllCoursesInCourseAndSectionOrder()
    {
        var reply = await _service.ListCourses(new ListCoursesRequest(), new TestServerCallContext());
        var courses = reply.Courses;

        Assert.Equal(6, courses.Count);
        Assert.Equal(
            ["DBI2020", "INT1001", "INT1001", "MTH1010", "NET2001", "WEB2010"],
            courses.Select(course => course.CourseCode));
        Assert.Equal(
            ["INT1001-01", "INT1001-02"],
            courses.Where(course => course.CourseCode == "INT1001").Select(course => course.SectionCode));
        Assert.Equal(40, courses.Single(course => course.Id == 1).AvailableSeats);
        Assert.Equal(1, courses.Single(course => course.Id == 3).AvailableSeats);
        Assert.Equal(0, courses.Single(course => course.Id == 4).AvailableSeats);
    }

    [Fact]
    public async Task GetCourse_ReturnsCourseWithComputedAvailableSeats()
    {
        var course = await _service.GetCourse(new GetCourseRequest { Id = 3 }, new TestServerCallContext());

        Assert.Equal("DBI2020-01", course.SectionCode);
        Assert.Equal(1, course.AvailableSeats);
    }

    [Fact]
    public async Task GetCourse_WhenMissing_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.GetCourse(new GetCourseRequest { Id = 999999 }, new TestServerCallContext()));

        Assert.Equal(StatusCode.NotFound, exception.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetCourse_WhenIdIsNotPositive_ThrowsInvalidArgument(int id)
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.GetCourse(new GetCourseRequest { Id = id }, new TestServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
    }

    [Fact]
    public async Task RegisterStudent_CreatesRegistrationAndIncrementsEnrolledCount()
    {
        var registration = await _service.RegisterStudent(
            new RegisterStudentRequest
            {
                CourseSectionId = 1,
                StudentCode = " SV001 "
            },
            new TestServerCallContext());
        var section = await _dbContext.CourseSections.AsNoTracking().SingleAsync(course => course.Id == 1);
        var savedRegistration = await _dbContext.CourseSectionRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.Id == registration.Id);

        Assert.Equal(1, registration.CourseSectionId);
        Assert.Equal("SV001", registration.StudentCode);
        Assert.Equal("SV001", savedRegistration.StudentCode);
        Assert.Equal(1, section.EnrolledCount);
    }

    [Fact]
    public async Task RegisterStudent_RejectsDuplicateStudentAndSectionButAllowsAnotherSection()
    {
        await _service.RegisterStudent(
            new RegisterStudentRequest
            {
                CourseSectionId = 1,
                StudentCode = "SV001"
            },
            new TestServerCallContext());

        var duplicate = await Assert.ThrowsAsync<RpcException>(
            () => _service.RegisterStudent(
                new RegisterStudentRequest
                {
                    CourseSectionId = 1,
                    StudentCode = " sv001 "
                },
                new TestServerCallContext()));

        var otherSection = await _service.RegisterStudent(
            new RegisterStudentRequest
            {
                CourseSectionId = 2,
                StudentCode = "SV001"
            },
            new TestServerCallContext());
        var firstSection = await _dbContext.CourseSections.AsNoTracking().SingleAsync(course => course.Id == 1);
        var registrations = await _dbContext.CourseSectionRegistrations.AsNoTracking().ToListAsync();

        Assert.Equal(StatusCode.AlreadyExists, duplicate.StatusCode);
        Assert.Equal(1, firstSection.EnrolledCount);
        Assert.Equal(2, otherSection.CourseSectionId);
        Assert.Equal(2, registrations.Count);
    }

    [Fact]
    public async Task RegisterStudent_WhenSectionIsFull_ThrowsResourceExhausted()
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.RegisterStudent(
                new RegisterStudentRequest
                {
                    CourseSectionId = 4,
                    StudentCode = "SV001"
                },
                new TestServerCallContext()));

        Assert.Equal(StatusCode.ResourceExhausted, exception.StatusCode);
        Assert.Empty(await _dbContext.CourseSectionRegistrations.ToListAsync());
    }

    [Fact]
    public async Task RegisterStudent_WhenSectionDoesNotExist_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.RegisterStudent(
                new RegisterStudentRequest
                {
                    CourseSectionId = 999999,
                    StudentCode = "SV001"
                },
                new TestServerCallContext()));

        Assert.Equal(StatusCode.NotFound, exception.StatusCode);
    }

    [Theory]
    [InlineData(0, "SV001")]
    [InlineData(1, " ")]
    [InlineData(1, "1234567890123456789012345678901")]
    public async Task RegisterStudent_WhenRequestIsInvalid_ThrowsInvalidArgument(
        int sectionId,
        string studentCode)
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.RegisterStudent(
                new RegisterStudentRequest
                {
                    CourseSectionId = sectionId,
                    StudentCode = studentCode
                },
                new TestServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
    }

    [Fact]
    public async Task CancelRegistration_RemovesRegistrationAndDecrementsEnrolledCount()
    {
        var created = await _service.RegisterStudent(
            new RegisterStudentRequest
            {
                CourseSectionId = 1,
                StudentCode = "SV001"
            },
            new TestServerCallContext());

        var cancelled = await _service.CancelRegistration(
            new CancelRegistrationRequest { Id = created.Id },
            new TestServerCallContext());
        var section = await _dbContext.CourseSections.AsNoTracking().SingleAsync(course => course.Id == 1);

        Assert.Equal(created.Id, cancelled.Id);
        Assert.Equal("SV001", cancelled.StudentCode);
        Assert.Equal(0, section.EnrolledCount);
        Assert.False(await _dbContext.CourseSectionRegistrations.AnyAsync(item => item.Id == created.Id));
    }

    [Fact]
    public async Task GetRegistration_WhenMissing_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.GetRegistration(
                new GetRegistrationRequest { Id = 999999 },
                new TestServerCallContext()));

        Assert.Equal(StatusCode.NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task CancelRegistration_WhenMissing_ThrowsNotFound()
    {
        var exception = await Assert.ThrowsAsync<RpcException>(
            () => _service.CancelRegistration(
                new CancelRegistrationRequest { Id = 999999 },
                new TestServerCallContext()));

        Assert.Equal(StatusCode.NotFound, exception.StatusCode);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(11, 10)]
    public async Task Database_RejectsEnrolledCountsOutsideCapacity(int enrolledCount, int capacity)
    {
        _dbContext.CourseSections.Add(CreateCourseSection(
            "TEST-COUNT",
            enrolledCount,
            capacity));

        await Assert.ThrowsAsync<DbUpdateException>(() => _dbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task Database_RejectsDuplicateSectionCode()
    {
        _dbContext.CourseSections.Add(CreateCourseSection("INT1001-01", 0, 10));

        await Assert.ThrowsAsync<DbUpdateException>(() => _dbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task Database_RejectsDuplicateStudentAndSectionRegistration()
    {
        _dbContext.CourseSectionRegistrations.AddRange(
            new CourseSectionRegistration { CourseSectionId = 1, StudentCode = "SV001" },
            new CourseSectionRegistration { CourseSectionId = 1, StudentCode = "SV001" });

        await Assert.ThrowsAsync<DbUpdateException>(() => _dbContext.SaveChangesAsync());
    }

    [Fact]
    public async Task Migration_CollapsesLegacyDuplicatesAndAdjustsEnrolledCount()
    {
        await using var legacyConnection = new SqliteConnection("Data Source=:memory:");
        await legacyConnection.OpenAsync();
        var options = new DbContextOptionsBuilder<CourseCapacityDbContext>()
            .UseSqlite(legacyConnection)
            .Options;
        await using var legacyDbContext = new CourseCapacityDbContext(options);
        await legacyDbContext.Database.MigrateAsync("20261203152317_AddCourseSectionRegistrations");

        legacyDbContext.CourseSectionRegistrations.AddRange(
            new CourseSectionRegistration { CourseSectionId = 1, StudentCode = " sv001 " },
            new CourseSectionRegistration { CourseSectionId = 1, StudentCode = "SV001" });
        var section = await legacyDbContext.CourseSections.SingleAsync(course => course.Id == 1);
        section.EnrolledCount = 2;
        await legacyDbContext.SaveChangesAsync();

        await legacyDbContext.Database.MigrateAsync();

        var registrations = await legacyDbContext.CourseSectionRegistrations.AsNoTracking().ToListAsync();
        var migratedSection = await legacyDbContext.CourseSections
            .AsNoTracking()
            .SingleAsync(course => course.Id == 1);
        Assert.Single(registrations);
        Assert.Equal("SV001", registrations[0].StudentCode);
        Assert.Equal(1, migratedSection.EnrolledCount);
    }

    [Fact]
    public async Task Database_RejectsNonPositiveCreditsAndCapacity()
    {
        _dbContext.CourseSections.Add(CreateCourseSection("TEST-CREDITS", 0, 10, credits: 0));
        _dbContext.CourseSections.Add(CreateCourseSection("TEST-CAPACITY", 0, 0));

        await Assert.ThrowsAsync<DbUpdateException>(() => _dbContext.SaveChangesAsync());
    }

    private static CourseSection CreateCourseSection(
        string sectionCode,
        int enrolledCount,
        int capacity,
        int credits = 3) =>
        new()
        {
            SectionCode = sectionCode,
            CourseCode = "TEST",
            CourseName = "Lớp thử nghiệm",
            Credits = credits,
            Lecturer = "Giảng viên giả",
            Semester = "2026-2027-1",
            Capacity = capacity,
            EnrolledCount = enrolledCount
        };

    private sealed class TestServerCallContext : ServerCallContext
    {
        protected override string MethodCore => "test-method";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "test-peer";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore => new();
        protected override Status StatusCore { get; set; }
        [AllowNull]
        protected override WriteOptions WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => null!;

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;

        protected override ContextPropagationToken CreatePropagationTokenCore(
            ContextPropagationOptions? options) =>
            throw new NotSupportedException();
    }
}
