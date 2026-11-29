using Microsoft.AspNetCore.Identity;
using SkillSwap.Features.Matching.Models;

namespace SkillSwap.Shared.Stubs;

// STUB: owned by Member 1 (Auth). Replace with the real ApplicationUser when merging.
// Keep properties here minimal; expand only via Member 1's implementation.
public class ApplicationUser : IdentityUser<int>
{
    public string  FullName      { get; set; } = string.Empty;
    public string? Specialty     { get; set; }
    public string? GitHubUrl     { get; set; }
    public string? PortfolioUrl  { get; set; }

    /// <summary>Decimal(5,2): e.g. 4.75. Default 0 (new user).</summary>
    public decimal TrustScore    { get; set; } = 0m;

    /// <summary>Comma-separated availability slots, e.g. "Mon-Evening,Wed-Evening,Sat-Morning".</summary>
    public string Availability   { get; set; } = string.Empty;

    public DateTime CreatedAt    { get; set; } = DateTime.UtcNow;

    // Navigation — EF Core will auto-discover
    public ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();
}
