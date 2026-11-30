using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Features.Learning.DTOs;

public sealed class UpdateLearningGoalDto
{
    [Required, MaxLength(500)]
    public string Goal { get; set; } = string.Empty;
}
