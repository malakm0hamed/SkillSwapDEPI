using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Features.Learning.Models;

public class Deliverable
{
    [Key]
    public int DeliverableId { get; set; }

    public int SessionId { get; set; }

    [MaxLength(500)]
    public string? Url { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public DateTime SubmittedAt { get; set; }
        = DateTime.UtcNow;
}