using System.ComponentModel.DataAnnotations;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Reviews.Models;

public class Review
{
    [Key]
    public int ReviewId { get; set; }

    public int SessionId { get; set; }

    public int ReviewerId { get; set; }

    [Range(1, 5)]
    public int Usefulness { get; set; }

    [Range(1, 5)]
    public int Communication { get; set; }

    [Range(1, 5)]
    public int Preparation { get; set; }

    [Range(1, 5)]
    public int ContentCoverage { get; set; }

    public decimal Rating { get; set; }

    [Required, MaxLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    // Navigation Property

    public ApplicationUser Reviewer { get; set; } = null!;
}