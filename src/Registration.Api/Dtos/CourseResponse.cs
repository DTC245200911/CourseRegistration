namespace Registration.Api.Dtos;

public sealed record CourseResponse(
    int Id,
    string SectionCode,
    string CourseCode,
    string CourseName,
    int Credits,
    string Lecturer,
    string Semester,
    int Capacity,
    int EnrolledCount,
    int AvailableSeats);
