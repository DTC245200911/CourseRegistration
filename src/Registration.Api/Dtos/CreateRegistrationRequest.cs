using System.ComponentModel.DataAnnotations;

namespace Registration.Api.Dtos;

/// <summary>Request payload for registering a student in a course section.</summary>
public sealed record CreateRegistrationRequest
{
    [Range(1, int.MaxValue)]
    public required int CourseSectionId { get; init; }

    [Required, StringLength(30, MinimumLength = 1)]
    public required string StudentCode { get; init; }
}
