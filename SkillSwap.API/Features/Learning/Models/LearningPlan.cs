using System.ComponentModel.DataAnnotations;
using SkillSwap.Shared.Stubs;
using SkillSwap.Features.Matching.Models;

namespace SkillSwap.Features.Learning.Models;

public enum LearningPlanStatus
{
    Draft = 0,
    Approved = 1,
    Completed = 2,
    Cancelled = 3
}

public class LearningPlan
{
    [Key]
    public int PlanId { get; set; }

    public int MentorId { get; set; }

    public int LearnerId { get; set; }

    public int SkillId { get; set; }

    [Required, MaxLength(500)]
    public string Goal { get; set; } = string.Empty;

    public LearningPlanStatus Status { get; set; }
        = LearningPlanStatus.Draft;

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public ApplicationUser Mentor { get; set; } = null!;

    public ApplicationUser Learner { get; set; } = null!;

    public Skill Skill { get; set; } = null!;
}