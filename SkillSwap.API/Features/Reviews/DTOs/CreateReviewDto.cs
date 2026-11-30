using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Features.Reviews.DTOs;

public class CreateReviewDto
{
    [Range(1, 5)]
    public int Usefulness { get; set; }

    [Range(1, 5)]
    public int Communication { get; set; }

    [Range(1, 5)]
    public int Preparation { get; set; }

    [Range(1, 5)]
    public int ContentCoverage { get; set; }

    [Required, MaxLength(1000)]
    public string Comment { get; set; } = string.Empty;
}