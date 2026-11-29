using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkillSwap.Shared.Stubs;

[ApiController]
[Authorize]
[Route("api/sessions")]
public sealed class SessionsController : ControllerBase
{
    [HttpPost("requests")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Request a skill exchange session")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status501NotImplemented)]
    public IActionResult RequestSession(SessionRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.MentorId < 1 || request.SkillId < 1)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Mentor and skill IDs must be positive."
            });

        return Problem(
            statusCode: StatusCodes.Status501NotImplemented,
            title: "Session booking is not available yet.",
            detail: "The session booking feature is still being built.");
    }
}

/// <summary>Mentor and skill identifiers for a future session request.</summary>
public sealed record SessionRequest
{
    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
    public int MentorId { get; init; }

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
    public int SkillId { get; init; }
}
