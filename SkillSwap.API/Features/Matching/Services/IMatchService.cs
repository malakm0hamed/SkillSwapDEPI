using SkillSwap.Features.Matching.Models;

namespace SkillSwap.Features.Matching.Services;

// ─── IMatchService ─────────────────────────────────────────────────────────────

/// <summary>
/// Public contract used by multiple team members.
/// Do NOT change method signatures without coordinating with the team.
/// </summary>
public interface IMatchService
{
    /// <summary>
    /// Returns up to 12 recommended mentors for the learner, ordered by Score desc,
    /// then TrustScore desc. Excludes the user themselves and users with no skills.
    /// </summary>
    Task<List<MatchDto>> GetRecommendationsAsync(
        int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Synchronous score computation (0–100) for a known learner/mentor pair.
    /// Uses the best-matching skill between the two users.
    /// Returns 0 if no matching skill exists (mentor doesn't offer what learner needs).
    /// </summary>
    int CalculateScore(int learnerId, int mentorId);

    /// <summary>Returns the per-component breakdown alongside the total score.</summary>
    Task<ScoreBreakdown> GetBreakdownAsync(
        int learnerId, int mentorId, CancellationToken cancellationToken = default);
}
