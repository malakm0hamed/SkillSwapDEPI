using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Features.Learning.DTOs;
using SkillSwap.Features.Learning.Services;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Learning.Controllers;

[ApiController]
[Authorize]
[Route("api/deliverables")]
public sealed class DeliverablesController : ControllerBase
{
    private readonly IDeliverableService _service;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IWebHostEnvironment _environment;

    public DeliverablesController(IDeliverableService service,
        UserManager<ApplicationUser> users, IWebHostEnvironment environment)
    {
        _service = service;
        _users = users;
        _environment = environment;
    }

    // Validation only. The global ApiAntiforgeryFilter protects this POST.
    [HttpPost("validate")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 12 * 1024 * 1024)]
    public async Task<IActionResult> Validate([FromForm] CreateDeliverableDto dto)
    {
        if (await _users.GetUserAsync(User) is null)
            return Unauthorized();

        var errors = _service.ValidateDeliverable(dto);
        if (errors.Count > 0)
        {
            ModelState.AddModelError("Deliverable", string.Join(" ", errors));
            return ValidationProblem(ModelState);
        }

        return Ok(new
        {
            isValid = true,
            saved = false,
            message = "Validation passed. Session integration is pending."
        });
    }

    [HttpGet("preview-data")]
    public async Task<IActionResult> PreviewData()
    {
        if (!_environment.IsDevelopment()) return NotFound();
        if (await _users.GetUserAsync(User) is null) return Unauthorized();

        var valid = _service.ValidateDeliverable(new CreateDeliverableDto
        {
            Url = "https://example.com/assignment"
        });
        var invalid = _service.ValidateDeliverable(new CreateDeliverableDto());
        return Ok(new
        {
            controllerWorking = true,
            validLinkAccepted = valid.Count == 0,
            emptySubmissionRejected = invalid.Count > 0,
            saved = false,
            sessionIntegrationPending = true
        });
    }
}
