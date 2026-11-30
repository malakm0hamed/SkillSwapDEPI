using SkillSwap.Features.Learning.Models;

namespace SkillSwap.Features.Learning.DTOs;

public sealed record LearningPlanResponse(
    int PlanId, int MentorId, int LearnerId, int SkillId,
    string MentorName, string LearnerName, string SkillName,
    string Goal, LearningPlanStatus Status, DateTime CreatedAt,
    bool IsMentor, bool IsLearner, bool CanEdit);
