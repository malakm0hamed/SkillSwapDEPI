using Microsoft.EntityFrameworkCore;
using SkillSwap.Data;
using SkillSwap.Features.Matching.Models;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Matching.Services;

public class MatchService : IMatchService
{
    private readonly AppDbContext                _db;
    private readonly ICompletedSessionsProvider  _sessions;

    public MatchService(AppDbContext db, ICompletedSessionsProvider sessions)
    {
        _db       = db;
        _sessions = sessions;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public async Task<List<MatchDto>> GetRecommendationsAsync(
        int userId, CancellationToken cancellationToken = default)
    {
        // 1. What the learner NEEDS
        var learnerNeeds = await _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == userId && us.Direction == SkillDirection.Need)
            .Select(us => new { us.SkillId, us.Level })
            .ToListAsync(cancellationToken);

        if (learnerNeeds.Count == 0)
            return new List<MatchDto>();

        var needSkillIds = learnerNeeds.Select(n => n.SkillId).ToList();

        // 2. What the learner OFFERS (for mutual detection)
        var learnerOfferIds = await _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == userId && us.Direction == SkillDirection.Offer)
            .Select(us => us.SkillId)
            .ToListAsync(cancellationToken);

        // 3. Find mentors who OFFER at least one skill the learner NEEDS
        var candidateMentorSkills = await _db.UserSkills
            .AsNoTracking()
            .Where(us => us.Direction == SkillDirection.Offer
                      && needSkillIds.Contains(us.SkillId)
                      && us.UserId != userId)
            .Include(us => us.Skill)
            .Include(us => us.User)
            .ToListAsync(cancellationToken);

        if (candidateMentorSkills.Count == 0)
            return new List<MatchDto>();

        // 4. Mentor needs (for mutual check)
        var mentorIds  = candidateMentorSkills.Select(us => us.UserId).Distinct().ToList();
        var mentorNeeds = await _db.UserSkills
            .AsNoTracking()
            .Where(us => mentorIds.Contains(us.UserId) && us.Direction == SkillDirection.Need)
            .Select(us => new { us.UserId, us.SkillId })
            .ToListAsync(cancellationToken);

        // 5. Learner availability
        var learner = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Availability })
            .FirstOrDefaultAsync(cancellationToken);

        var learnerSlots = ParseSlots(learner?.Availability ?? "");

        // 6. Score each candidate mentor (best skill per mentor)
        var grouped = candidateMentorSkills.GroupBy(us => us.UserId);

        var scored = new List<MatchDto>();

        foreach (var group in grouped)
        {
            var mentor = group.First().User;

            bool isMutual = learnerOfferIds.Count > 0 &&
                            mentorNeeds.Any(mn => mn.UserId == mentor.Id
                                               && learnerOfferIds.Contains(mn.SkillId));

            int completedCount = _sessions.GetCompletedCount(mentor.Id);
            bool isNew         = completedCount < 3;

            var mentorSlots   = ParseSlots(mentor.Availability);
            double availability = CalculateAvailability(learnerSlots, mentorSlots);

            // Pick the best-scoring skill for this mentor
            UserSkill? bestSkill = null;
            int        bestScore = -1;

            foreach (var mentorSkill in group)
            {
                var need = learnerNeeds.FirstOrDefault(n => n.SkillId == mentorSkill.SkillId);
                if (need is null) continue;

                double skillFit   = isMutual ? 1.0 : 0.85;
                double levelFit   = CalculateLevelFit(mentorSkill.Level, need.Level);
                double trustFactor = CalculateTrustFactor(mentor.TrustScore, completedCount);

                int score = ClampScore(
                    (int)Math.Round(50 * skillFit + 20 * levelFit + 15 * trustFactor + 15 * availability));

                if (score > bestScore)
                {
                    bestScore = score;
                    bestSkill = mentorSkill;
                }
            }

            if (bestSkill is null || bestScore < 0) continue;

            scored.Add(new MatchDto(
                MentorId   : mentor.Id,
                MentorName : mentor.FullName,
                Specialty  : mentor.Specialty,
                SkillId    : bestSkill.SkillId,
                SkillName  : bestSkill.Skill.Name,
                MentorLevel: bestSkill.Level,
                IsVerified : bestSkill.IsVerified,
                IsMutual   : isMutual,
                Score      : bestScore,
                TrustScore : mentor.TrustScore,
                IsNew      : isNew
            ));
        }

        return scored
            .OrderByDescending(m => m.Score)
            .ThenByDescending(m => m.TrustScore)
            .Take(12)
            .ToList();
    }

    /// <inheritdoc/>
    public int CalculateScore(int learnerId, int mentorId)
    {
        // Synchronous version — loads minimal data
        var learnerNeeds = _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == learnerId && us.Direction == SkillDirection.Need)
            .Select(us => new { us.SkillId, us.Level })
            .ToList();

        if (learnerNeeds.Count == 0) return 0;

        var learnerOfferIds = _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == learnerId && us.Direction == SkillDirection.Offer)
            .Select(us => us.SkillId)
            .ToList();

        var mentorOffers = _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == mentorId && us.Direction == SkillDirection.Offer)
            .Select(us => new { us.SkillId, us.Level })
            .ToList();

        var matchingPairs = mentorOffers
            .Join(learnerNeeds,
                  o => o.SkillId,
                  n => n.SkillId,
                  (o, n) => new { MentorLevel = o.Level, NeedLevel = n.Level })
            .ToList();

        if (matchingPairs.Count == 0) return 0;   // SkillFit = 0 → excluded

        var mentorNeedIds = _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == mentorId && us.Direction == SkillDirection.Need)
            .Select(us => us.SkillId)
            .ToList();

        bool isMutual = learnerOfferIds.Any(id => mentorNeedIds.Contains(id));

        var learnerAvail = _db.Users.AsNoTracking()
            .Where(u => u.Id == learnerId)
            .Select(u => u.Availability)
            .FirstOrDefault() ?? "";

        var mentorAvail = _db.Users.AsNoTracking()
            .Where(u => u.Id == mentorId)
            .Select(u => u.Availability)
            .FirstOrDefault() ?? "";

        var mentorUser = _db.Users.AsNoTracking()
            .Where(u => u.Id == mentorId)
            .Select(u => new { u.TrustScore })
            .FirstOrDefault();

        double skillFit    = isMutual ? 1.0 : 0.85;
        int completed      = _sessions.GetCompletedCount(mentorId);
        double trustFactor = CalculateTrustFactor(mentorUser?.TrustScore ?? 0m, completed);
        double availability = CalculateAvailability(ParseSlots(learnerAvail), ParseSlots(mentorAvail));

        // Best level fit among matching pairs
        double levelFit = matchingPairs.Max(p => CalculateLevelFit(p.MentorLevel, p.NeedLevel));

        return ClampScore(
            (int)Math.Round(50 * skillFit + 20 * levelFit + 15 * trustFactor + 15 * availability));
    }

    /// <inheritdoc/>
    public async Task<ScoreBreakdown> GetBreakdownAsync(
        int learnerId, int mentorId, CancellationToken cancellationToken = default)
    {
        var learnerNeeds = await _db.UserSkills.AsNoTracking()
            .Where(us => us.UserId == learnerId && us.Direction == SkillDirection.Need)
            .Select(us => new { us.SkillId, us.Level })
            .ToListAsync(cancellationToken);

        var learnerOfferIds = await _db.UserSkills.AsNoTracking()
            .Where(us => us.UserId == learnerId && us.Direction == SkillDirection.Offer)
            .Select(us => us.SkillId)
            .ToListAsync(cancellationToken);

        var mentorOffers = await _db.UserSkills.AsNoTracking()
            .Where(us => us.UserId == mentorId && us.Direction == SkillDirection.Offer)
            .Select(us => new { us.SkillId, us.Level })
            .ToListAsync(cancellationToken);

        var mentorNeedIds = await _db.UserSkills.AsNoTracking()
            .Where(us => us.UserId == mentorId && us.Direction == SkillDirection.Need)
            .Select(us => us.SkillId)
            .ToListAsync(cancellationToken);

        var matchingPairs = mentorOffers
            .Join(learnerNeeds, o => o.SkillId, n => n.SkillId,
                (o, n) => new { o.Level, NeedLevel = n.Level })
            .ToList();

        bool isMutual = learnerOfferIds.Any(id => mentorNeedIds.Contains(id));

        double skillFit = matchingPairs.Count == 0 ? 0.0 : (isMutual ? 1.0 : 0.85);
        double levelFit = matchingPairs.Count == 0 ? 0.0
            : matchingPairs.Max(p => CalculateLevelFit(p.Level, p.NeedLevel));

        var mentorUser = await _db.Users.AsNoTracking()
            .Where(u => u.Id == mentorId)
            .Select(u => new { u.TrustScore, u.Availability })
            .FirstOrDefaultAsync(cancellationToken);

        var learnerAvail = await _db.Users.AsNoTracking()
            .Where(u => u.Id == learnerId)
            .Select(u => u.Availability)
            .FirstOrDefaultAsync(cancellationToken) ?? "";

        int completed      = _sessions.GetCompletedCount(mentorId);
        double trustFactor = CalculateTrustFactor(mentorUser?.TrustScore ?? 0m, completed);
        double availability = CalculateAvailability(
            ParseSlots(learnerAvail),
            ParseSlots(mentorUser?.Availability ?? ""));

        int total = ClampScore(
            (int)Math.Round(50 * skillFit + 20 * levelFit + 15 * trustFactor + 15 * availability));

        return new ScoreBreakdown(skillFit, levelFit, trustFactor, availability, total);
    }

    // ── Helper calculation methods (public static for unit testing) ───────────

    /// <summary>
    /// LevelFit: 1.0 if gap ≤ 1 and mentor ≥ desired; 0.7 if gap > 1 (overqualified);
    /// 0.5 if gap is 1 below; 0.2 if gap is 2+ below.
    /// </summary>
    public static double CalculateLevelFit(SkillLevel mentorLevel, SkillLevel desiredLevel)
    {
        int gap = (int)mentorLevel - (int)desiredLevel;
        return gap switch
        {
            >= 0 when gap <= 1 => 1.0,
            > 1                => 0.7,
            -1                 => 0.5,
            _                  => 0.2   // gap <= -2
        };
    }

    /// <summary>
    /// TrustFactor: if fewer than 3 completed sessions → neutral 0.5 (IsNew).
    /// Otherwise: (TrustScore / 5) * 0.7 + min(completedCount / 10, 1) * 0.3.
    /// </summary>
    public static double CalculateTrustFactor(decimal trustScore, int completedCount)
    {
        if (completedCount < 3) return 0.5;
        double normalized = (double)(trustScore / 5m);
        return normalized * 0.7 + Math.Min(completedCount / 10.0, 1.0) * 0.3;
    }

    /// <summary>
    /// Availability: |overlap| / |learner slots|. If either is empty → 0.5.
    /// </summary>
    public static double CalculateAvailability(HashSet<string> learnerSlots, HashSet<string> mentorSlots)
    {
        if (learnerSlots.Count == 0 || mentorSlots.Count == 0) return 0.5;
        int overlap = learnerSlots.Count(s => mentorSlots.Contains(s));
        return (double)overlap / learnerSlots.Count;
    }

    public static HashSet<string> ParseSlots(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                                  StringComparer.OrdinalIgnoreCase);

    private static int ClampScore(int raw) => Math.Clamp(raw, 0, 100);
}
