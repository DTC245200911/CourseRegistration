using Microsoft.AspNetCore.Mvc;
using Registration.Api.Clients;
using Registration.Api.Dtos;

namespace Registration.Api.Controllers;

[ApiController]
[Route("courses")]
public sealed class CoursesController(ICourseCatalogClient courseCatalogClient) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CourseResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> GetCourses(
        CancellationToken cancellationToken)
    {
        var courses = await courseCatalogClient.ListCoursesAsync(cancellationToken);
        return Ok(courses);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<CourseResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseResponse>> GetCourse(
        int id,
        CancellationToken cancellationToken)
    {
        var course = await courseCatalogClient.GetCourseAsync(id, cancellationToken);
        return Ok(course);
    }
}
