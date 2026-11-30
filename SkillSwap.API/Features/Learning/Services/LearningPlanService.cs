using Microsoft.EntityFrameworkCore;
using SkillSwap.Data;
using SkillSwap.Features.Learning.Models;

namespace SkillSwap.Features.Learning.Services;

public class LearningPlanService : ILearningPlanService
{
    private readonly AppDbContext _context;

    public LearningPlanService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<LearningPlan?> GetPlanAsync(int planId, int userId)
    {
        return await _context.LearningPlans
            .AsNoTracking()
            .Include(p => p.Mentor)
            .Include(p => p.Learner)
            .Include(p => p.Skill)
            .FirstOrDefaultAsync(p => p.PlanId == planId &&
                (p.MentorId == userId || p.LearnerId == userId));
    }

    public async Task<List<LearningPlan>> GetUserPlansAsync(int userId)
    {
        return await _context.LearningPlans
            .AsNoTracking()
            .Include(p => p.Mentor)
            .Include(p => p.Learner)
            .Include(p => p.Skill)
            .Where(p => p.MentorId == userId || p.LearnerId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> UpdatePlanAsync(int planId, int mentorId, string goal)
    {
        if (string.IsNullOrWhiteSpace(goal) || goal.Trim().Length > 500)
            return false;

        var plan = await _context.LearningPlans.FirstOrDefaultAsync(p =>
            p.PlanId == planId && p.MentorId == mentorId &&
            p.Status == LearningPlanStatus.Draft);

        if (plan is null)
            return false;

        plan.Goal = goal.Trim();
        await _context.SaveChangesAsync();
        return true;
    }

    // Preliminary status transition only. Before exposing this operation in
    // a controller, integrate session validation and the agreed escrow flow.
    public async Task<bool> ApprovePlanAsync(int planId, int learnerId)
    {
        var plan = await _context.LearningPlans.FirstOrDefaultAsync(p =>
            p.PlanId == planId && p.LearnerId == learnerId &&
            p.Status == LearningPlanStatus.Draft);

        if (plan is null)
            return false;

        plan.Status = LearningPlanStatus.Approved;
        await _context.SaveChangesAsync();
        return true;
    }
}
