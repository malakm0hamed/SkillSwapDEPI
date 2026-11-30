using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Features.Reviews.DTOs;
using SkillSwap.Features.Reviews.Services;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Reviews.Controllers;

[ApiController]
[Authorize]
[Route("api/reviews")]
public sealed class ReviewsController : ControllerBase
{
    private readonly IReviewService _service;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;

    public ReviewsController(
        IReviewService service,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment)
    {
        _service = service;
        _userManager = userManager;
        _environment = environment;
    }

    // Validation only: no session data is accessed or persisted.
    // CSRF protection is provided by the global ApiAntiforgeryFilter.
    [HttpPost("validate")]
    public async Task<IActionResult> Validate([FromBody] CreateReviewDto dto)
    {
        if (await _userManager.GetUserAsync(User) is null)
            return Unauthorized();

        var errors = _service.ValidateReview(dto);
        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    ["review"] = errors.ToArray()
                })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Review validation failed."
            });
        }

        return Ok(new
        {
            isValid = true,
            rating = _service.CalculateRating(dto),
            saved = false,
            message = "Validation passed. Session integration is pending."
        });
    }

    // Development-only smoke test using synthetic data.
    [HttpGet("preview-data")]
    public async Task<IActionResult> PreviewData()
    {
        if (!_environment.IsDevelopment()) return NotFound();
        if (await _userManager.GetUserAsync(User) is null)
            return Unauthorized();

        var valid = new CreateReviewDto
        {
            Usefulness = 5,
            Communication = 4,
            Preparation = 3,
            ContentCoverage = 5,
            Comment = "Useful session."
        };
        var invalid = new CreateReviewDto
        {
            Usefulness = 6,
            Communication = 4,
            Preparation = 3,
            ContentCoverage = 5,
            Comment = "Useful session."
        };
        var emptyComment = new CreateReviewDto
        {
            Usefulness = 5,
            Communication = 4,
            Preparation = 3,
            ContentCoverage = 5,
            Comment = string.Empty
        };
        var accepted = _service.ValidateReview(valid).Count == 0;
        return Ok(new
        {
            controllerWorking = true,
            validReviewAccepted = accepted,
            invalidRatingRejected = _service.ValidateReview(invalid).Count > 0,
            emptyCommentRejected = _service.ValidateReview(emptyComment).Count > 0,
            rating = accepted ? (decimal?)_service.CalculateRating(valid) : null,
            saved = false,
            sessionIntegrationPending = true
        });
    }
}
