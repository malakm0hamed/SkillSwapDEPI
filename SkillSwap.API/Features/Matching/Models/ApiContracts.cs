namespace SkillSwap.Features.Matching.Models;

/// <summary>A skill in the public skill catalog.</summary>
public sealed record SkillResponse(int SkillId, string Name, string Category);

/// <summary>A skill saved to the current user's profile.</summary>
public sealed record UserSkillResponse(
    int SkillId,
    string SkillName,
    string Category,
    SkillDirection Direction,
    SkillLevel Level,
    bool IsVerified);

/// <summary>The current user's saved skills and profile completion state.</summary>
public sealed record MySkillsResponse(
    IReadOnlyList<UserSkillResponse> Skills,
    bool IsProfileComplete,
    int CompletionPercent);

/// <summary>Payload for assigning or updating a skill on the current user's profile.</summary>
public sealed record SetUserSkillRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public required SkillLevel Level { get; init; }
}

/// <summary>A skill offered by a potential mentor.</summary>
public sealed record OfferedSkillResponse(
    int SkillId,
    string SkillName,
    SkillLevel Level,
    bool IsVerified);

/// <summary>A person and their offers returned by the skill browse endpoint.</summary>
public sealed record UserCardResponse(
    int UserId,
    string FullName,
    string? Specialty,
    decimal TrustScore,
    bool IsNew,
    bool IsMutual,
    int MatchScore,
    IReadOnlyList<OfferedSkillResponse> OfferedSkills);

/// <summary>Filtered, paginated results for the skill browse page.</summary>
public sealed record BrowseResponse(
    IReadOnlyList<UserCardResponse> Users,
    IReadOnlyList<string> Categories,
    IReadOnlyList<SkillResponse> Skills,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

/// <summary>A recommended mentor and the component score details shown in the UI.</summary>
public sealed record MatchCardResponse(MatchDto Match, ScoreBreakdown Breakdown);

/// <summary>Recommendations and profile completion state for the current user.</summary>
public sealed record MatchesResponse(
    IReadOnlyList<MatchCardResponse> Matches,
    bool IsProfileComplete);
