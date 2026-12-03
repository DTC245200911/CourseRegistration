namespace Registration.Api.Dtos;

/// <summary>Represents a student's registration in a course section.</summary>
public sealed record RegistrationResponse(
    int Id,
    int CourseSectionId,
    string StudentCode);
