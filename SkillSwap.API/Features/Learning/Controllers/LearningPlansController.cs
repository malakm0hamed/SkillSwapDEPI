using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SkillSwap.Features.Learning.DTOs;
using SkillSwap.Features.Learning.Models;
using SkillSwap.Features.Learning.Services;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Learning.Controllers;

[ApiController]
[Authorize]
[Route("api/learning-plans")]
public sealed class LearningPlansController : ControllerBase
{
    private readonly ILearningPlanService _service;
    private readonly UserManager<ApplicationUser> _users;

    public LearningPlansController(ILearningPlanService service,
        UserManager<ApplicationUser> users)
    {
        _service = service;
        _users = users;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LearningPlanResponse>>> Get()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var plans = await _service.GetUserPlansAsync(user.Id);
        return Ok(plans.Select(p => ToResponse(p, user.Id)).ToArray());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LearningPlanResponse>> GetById(int id)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var plan = await _service.GetPlanAsync(id, user.Id);
        if (plan is null) return NotFound();
        return Ok(ToResponse(plan, user.Id));
    }

    [HttpPut("{id:int}/goal")]
    public async Task<IActionResult> UpdateGoal(int id, [FromBody] UpdateLearningGoalDto request)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var plan = await _service.GetPlanAsync(id, user.Id);
        if (plan is null) return NotFound();
        if (plan.MentorId != user.Id) return Forbid();
        if (plan.Status != LearningPlanStatus.Draft)
            return Problem(statusCode: 409, title: "Only draft plans can be edited.");
        if (string.IsNullOrWhiteSpace(request.Goal))
            return Problem(statusCode: 400, title: "A learning goal is required.");
        if (!await _service.UpdatePlanAsync(id, user.Id, request.Goal))
            return Problem(statusCode: 409, title: "The learning plan could not be updated.");
        return NoContent();
    }

    private static LearningPlanResponse ToResponse(LearningPlan p, int userId) => new(
        p.PlanId, p.MentorId, p.LearnerId, p.SkillId,
        p.Mentor.FullName, p.Learner.FullName, p.Skill.Name,
        p.Goal, p.Status, p.CreatedAt,
        p.MentorId == userId, p.LearnerId == userId,
        p.MentorId == userId && p.Status == LearningPlanStatus.Draft);
}
