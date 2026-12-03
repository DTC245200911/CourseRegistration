using Microsoft.AspNetCore.Mvc;
using Registration.Api.Clients;
using Registration.Api.Dtos;

namespace Registration.Api.Controllers;

[ApiController]
[Route("registrations")]
public sealed class RegistrationsController(ICourseCatalogClient courseCatalogClient) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationResponse>> Register(
        CreateRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var registration = await courseCatalogClient.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetRegistration),
            new { id = registration.Id },
            registration);
    }

    [HttpGet("{id:int}", Name = nameof(GetRegistration))]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistrationResponse>> GetRegistration(
        int id,
        CancellationToken cancellationToken)
    {
        var registration = await courseCatalogClient.GetRegistrationAsync(id, cancellationToken);
        return Ok(registration);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(
        int id,
        CancellationToken cancellationToken)
    {
        await courseCatalogClient.CancelRegistrationAsync(id, cancellationToken);
        return NoContent();
    }
}
