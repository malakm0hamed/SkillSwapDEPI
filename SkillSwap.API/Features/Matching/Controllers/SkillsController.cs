using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Features.Matching.Models;
using SkillSwap.Features.Matching.Services;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Matching.Controllers;

[ApiController]
[Authorize]
[Route("api/skills")]
public sealed class SkillsController : ControllerBase
{
    private const int PageSize = 9;
    private readonly ISkillService _skillService;
    private readonly IMatchService _matchService;
    private readonly UserManager<ApplicationUser> _userManager;

    public SkillsController(
        ISkillService skillService,
        IMatchService matchService,
        UserManager<ApplicationUser> userManager)
    {
        _skillService = skillService;
        _matchService = matchService;
        _userManager = userManager;
    }

    [HttpGet("catalog")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Get the skill catalog")]
    [ProducesResponseType<IReadOnlyList<SkillResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SkillResponse>>> GetCatalog(CancellationToken cancellationToken)
    {
        var skills = await _skillService.GetCatalogAsync(cancellationToken);
        return Ok(skills.Select(skill =>
            new SkillResponse(skill.SkillId, skill.Name, skill.Category)).ToList());
    }

    [HttpGet("mine")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Get the current user's skills")]
    [ProducesResponseType<MySkillsResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MySkillsResponse>> GetMine(CancellationToken cancellationToken)
    {
        var userSkills = await _skillService.GetUserSkillsAsync(GetUserId(), cancellationToken);
        var skills = userSkills.Select(skill => new UserSkillResponse(
            skill.SkillId,
            skill.Skill.Name,
            skill.Skill.Category,
            skill.Direction,
            skill.Level,
            skill.IsVerified)).ToList();
        var hasOffer = skills.Any(skill => skill.Direction == SkillDirection.Offer);
        var hasNeed = skills.Any(skill => skill.Direction == SkillDirection.Need);
        var complete = hasOffer && hasNeed;
        var percent = complete ? 100 : hasOffer || hasNeed ? 50 : 0;

        return Ok(new MySkillsResponse(skills, complete, percent));
    }

    [HttpPut("mine/{skillId:int}/{direction}")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Add or update a skill on the current user's profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetMine(
        int skillId,
        SkillDirection direction,
        SetUserSkillRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(direction) || !Enum.IsDefined(request.Level))
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid skill direction or level."
            });

        var catalog = await _skillService.GetCatalogAsync(cancellationToken);
        if (catalog.All(skill => skill.SkillId != skillId))
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Skill not found."
            });

        try
        {
            await _skillService.AddOrUpdateUserSkillAsync(
                GetUserId(), skillId, direction, request.Level, cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Skill conflicts with your existing profile.",
                Detail = exception.Message
            });
        }

        return NoContent();
    }

    [HttpDelete("mine/{skillId:int}/{direction}")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Remove a skill from the current user's profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveMine(
        int skillId,
        SkillDirection direction,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(direction))
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid skill direction."
            });

        await _skillService.RemoveUserSkillAsync(
            GetUserId(), skillId, direction, cancellationToken);
        return NoContent();
    }

    [HttpGet("browse")]
    [Microsoft.AspNetCore.Http.EndpointSummary("Browse and filter potential skill mentors")]
    [ProducesResponseType<BrowseResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BrowseResponse>> Browse(
        [FromQuery] string? query,
        [FromQuery] string? category,
        [FromQuery] int? skillId,
        [FromQuery] SkillLevel? level,
        [FromQuery] bool verifiedOnly = false,
        [FromQuery] bool mutualOnly = false,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Page must be greater than zero."
            });

        var userId = GetUserId();
        var (items, total) = await _skillService.SearchAsync(
            userId, query, category, skillId, level, verifiedOnly, mutualOnly,
            page, PageSize, cancellationToken);
        var catalog = await _skillService.GetCatalogAsync(cancellationToken);
        var cards = new List<UserCardResponse>(items.Count);

        foreach (var item in items)
        {
            cards.Add(new UserCardResponse(
                item.UserId,
                item.FullName,
                item.Specialty,
                item.TrustScore,
                item.TrustScore == 0m,
                item.IsMutual,
                _matchService.CalculateScore(userId, item.UserId),
                item.OfferedSkills.Select(skill => new OfferedSkillResponse(
                    skill.SkillId, skill.SkillName, skill.Level, skill.IsVerified)).ToList()));
        }

        return Ok(new BrowseResponse(
            cards,
            catalog.Select(skill => skill.Category).Distinct().OrderBy(value => value).ToList(),
            catalog.Select(skill => new SkillResponse(skill.SkillId, skill.Name, skill.Category)).ToList(),
            total,
            page,
            PageSize,
            (int)Math.Ceiling((double)total / PageSize)));
    }

    private int GetUserId() => int.Parse(_userManager.GetUserId(User)!);
}
