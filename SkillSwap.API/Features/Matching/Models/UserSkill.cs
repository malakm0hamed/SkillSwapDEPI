using SkillSwap.Shared.Stubs;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SkillSwap.Features.Matching.Models;

/// <summary>
/// Composite PK: (UserId, SkillId, Direction).
/// Stored with enums as tinyint via EF value converters configured in AppDbContext.
/// </summary>
public class UserSkill
{
    public int UserId { get; set; }

    public int SkillId { get; set; }

    /// <summary>Offer = 1, Need = 2 — stored as tinyint.</summary>
    public SkillDirection Direction { get; set; }

    /// <summary>Beginner = 1, Intermediate = 2, Advanced = 3 — stored as tinyint.</summary>
    public SkillLevel Level { get; set; }

    public bool IsVerified { get; set; } = false;

    // Navigations
    public ApplicationUser User  { get; set; } = null!;
    public Skill           Skill { get; set; } = null!;
}
