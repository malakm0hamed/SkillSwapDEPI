using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkillSwap.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/health")]
public sealed class HomeController : ControllerBase
{
    [HttpGet]
    [Microsoft.AspNetCore.Http.EndpointSummary("Check API health")]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    public ActionResult<HealthResponse> Get(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Ok(new HealthResponse("ok", "SkillSwap API"));
    }
}

/// <summary>Service health response returned by the API root health route.</summary>
public sealed record HealthResponse(string Status, string Service);
