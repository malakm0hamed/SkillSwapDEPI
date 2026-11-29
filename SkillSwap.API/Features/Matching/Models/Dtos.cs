using SkillSwap.Features.Matching.Models;

namespace SkillSwap.Features.Matching.Models;

// ─── DTOs (cross-layer contracts; teammates depend on MatchDto) ───────────────

/// <summary>
/// Public contract used by IMatchService. Do NOT rename or reorder constructor parameters
/// without coordinating with all team members.
/// </summary>
public sealed record MatchDto(
    int       MentorId,
    string    MentorName,
    string?   Specialty,
    int       SkillId,
    string    SkillName,
    SkillLevel MentorLevel,
    bool      IsVerified,
    bool      IsMutual,
    int       Score,
    decimal   TrustScore,
    bool      IsNew
);

/// <summary>Score breakdown shown in the "Why this score?" accordion.</summary>
public sealed record ScoreBreakdown(
    double SkillFit,
    double LevelFit,
    double TrustFactor,
    double Availability,
    int    Total
);
