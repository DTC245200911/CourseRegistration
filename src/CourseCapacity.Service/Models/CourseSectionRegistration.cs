namespace CourseCapacity.Service.Models;

public sealed class CourseSectionRegistration
{
    public int Id { get; set; }

    public int CourseSectionId { get; set; }

    public string StudentCode { get; set; } = string.Empty;

    public CourseSection CourseSection { get; set; } = null!;
}
