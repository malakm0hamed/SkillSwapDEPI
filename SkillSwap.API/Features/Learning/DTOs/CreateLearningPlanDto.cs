
using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Features.Learning.DTOs;

public class CreateLearningPlanDto
{
    [Range(1, int.MaxValue)]
    public int SessionId { get; set; }

    [Required, MaxLength(500)]
    public string Goal { get; set; } = string.Empty;

    [Required, MinLength(1), MaxLength(255)]
    public List<SessionItemDto> Sessions { get; set; } = new();
}

public class SessionItemDto
{
    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 255)]
    public int SequenceNo { get; set; }

    [Required, MaxLength(500)]
    public string ExpectedOutcome { get; set; } = string.Empty;
}
