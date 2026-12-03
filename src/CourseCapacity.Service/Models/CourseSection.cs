namespace CourseCapacity.Service.Models;

public sealed class CourseSection
{
    public int Id { get; set; }

    public string SectionCode { get; set; } = string.Empty;

    public string CourseCode { get; set; } = string.Empty;

    public string CourseName { get; set; } = string.Empty;

    public int Credits { get; set; }

    public string Lecturer { get; set; } = string.Empty;

    public string Semester { get; set; } = string.Empty;

    public int Capacity { get; set; }

    public int EnrolledCount { get; set; }

    public ICollection<CourseSectionRegistration> Registrations { get; } = [];

    public int AvailableSeats => Capacity - EnrolledCount;
}
