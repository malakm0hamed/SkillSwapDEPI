using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Features.Matching.Models;
using SkillSwap.Features.Matching.Services;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Matching.Controllers;

[ApiController]
[Authorize]
[Route("api/matches")]
public sealed class MatchesController : ControllerBase
{
    private readonly IMatchService _matchService;
    private readonly ISkillService _skillService;
    private readonly UserManager<ApplicationUser> _userManager;

    public MatchesController(
        IMatchService matchService,
        ISkillService skillService,
        UserManager<ApplicationUser> userManager)
    {
        _matchService = matchService;
        _skillService = skillService;
        _userManager = userManager;
    }

    [HttpGet]
    [Microsoft.AspNetCore.Http.EndpointSummary("Get personalized skill exchange recommendations")]
    [ProducesResponseType<MatchesResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MatchesResponse>> Get(CancellationToken cancellationToken)
    {
        var userId = int.Parse(_userManager.GetUserId(User)!);
        var userSkills = await _skillService.GetUserSkillsAsync(userId, cancellationToken);
        var isComplete = userSkills.Any(skill => skill.Direction == SkillDirection.Offer)
                      && userSkills.Any(skill => skill.Direction == SkillDirection.Need);
        var matches = await _matchService.GetRecommendationsAsync(userId, cancellationToken);
        var cards = new List<MatchCardResponse>(matches.Count);

        foreach (var match in matches)
        {
            var breakdown = await _matchService.GetBreakdownAsync(
                userId, match.MentorId, cancellationToken);
            cards.Add(new MatchCardResponse(match, breakdown));
        }

        return Ok(new MatchesResponse(cards, isComplete));
    }
}
