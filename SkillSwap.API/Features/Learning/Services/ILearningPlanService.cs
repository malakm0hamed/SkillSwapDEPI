using SkillSwap.Features.Learning.Models;

namespace SkillSwap.Features.Learning.Services;

public interface ILearningPlanService
{
    Task<LearningPlan?> GetPlanAsync(int planId, int userId);
    Task<List<LearningPlan>> GetUserPlansAsync(int userId);
    Task<bool> UpdatePlanAsync(int planId, int mentorId, string goal);
    Task<bool> ApprovePlanAsync(int planId, int learnerId);
}
