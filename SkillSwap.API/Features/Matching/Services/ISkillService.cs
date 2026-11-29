using SkillSwap.Features.Matching.Models;

namespace SkillSwap.Features.Matching.Services;

// ─── ISkillService ─────────────────────────────────────────────────────────────

public interface ISkillService
{
    /// <summary>Returns all skills ordered by category, then name.</summary>
    Task<List<Skill>> GetCatalogAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns all UserSkills for the given user (with Skill navigation populated).</summary>
    Task<List<UserSkill>> GetUserSkillsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or updates a UserSkill. Throws InvalidOperationException on:
    /// - Duplicate (same skill+direction already exists)
    /// - User trying to Offer AND Need the same skill
    /// </summary>
    Task AddOrUpdateUserSkillAsync(
        int userId, int skillId, SkillDirection direction, SkillLevel level,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the UserSkill identified by (userId, skillId, direction).</summary>
    Task RemoveUserSkillAsync(
        int userId, int skillId, SkillDirection direction,
        CancellationToken cancellationToken = default);

    /// <summary>Filtered + paged search returning (items, totalCount).</summary>
    Task<(List<UserCardData> Items, int TotalCount)> SearchAsync(
        int         currentUserId,
        string?     query,
        string?     category,
        int?        skillId,
        SkillLevel? level,
        bool        verifiedOnly,
        bool        mutualOnly,
        int         page,
        int         pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>Flat projection used by the Browse page — not a DB entity.</summary>
public sealed record UserCardData(
    int              UserId,
    string           FullName,
    string?          Specialty,
    decimal          TrustScore,
    string           Availability,
    bool             IsMutual,
    List<UserSkillItem> OfferedSkills
);

public sealed record UserSkillItem(int SkillId, string SkillName, SkillLevel Level, bool IsVerified);
