using Microsoft.EntityFrameworkCore;
using SkillSwap.Data;
using SkillSwap.Features.Matching.Models;

namespace SkillSwap.Features.Matching.Services;

public class SkillService : ISkillService
{
    private readonly AppDbContext _db;

    public SkillService(AppDbContext db) => _db = db;

    // ── Catalog ───────────────────────────────────────────────────────────────

    public Task<List<Skill>> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        _db.Skills
           .AsNoTracking()
           .OrderBy(s => s.Category)
           .ThenBy(s => s.Name)
           .ToListAsync(cancellationToken);

    // ── User skills ───────────────────────────────────────────────────────────

    public Task<List<UserSkill>> GetUserSkillsAsync(
        int userId, CancellationToken cancellationToken = default) =>
        _db.UserSkills
           .AsNoTracking()
           .Where(us => us.UserId == userId)
           .Include(us => us.Skill)
           .OrderBy(us => us.Skill.Category)
           .ThenBy(us => us.Skill.Name)
           .ToListAsync(cancellationToken);

    // ── Add / Update ──────────────────────────────────────────────────────────

    public async Task AddOrUpdateUserSkillAsync(
        int userId, int skillId, SkillDirection direction, SkillLevel level,
        CancellationToken cancellationToken = default)
    {
        // Guard: cannot Offer AND Need the same skill
        var opposite = direction == SkillDirection.Offer ? SkillDirection.Need : SkillDirection.Offer;
        bool hasOpposite = await _db.UserSkills
            .AnyAsync(us => us.UserId == userId && us.SkillId == skillId && us.Direction == opposite,
                cancellationToken);

        if (hasOpposite)
            throw new InvalidOperationException(
                "You cannot both Offer and Need the same skill.");

        var existing = await _db.UserSkills
            .FirstOrDefaultAsync(us => us.UserId == userId
                                    && us.SkillId == skillId
                                    && us.Direction == direction, cancellationToken);

        if (existing is not null)
        {
            // Update level on existing record
            existing.Level = level;
            _db.UserSkills.Update(existing);
        }
        else
        {
            await _db.UserSkills.AddAsync(new UserSkill
            {
                UserId    = userId,
                SkillId   = skillId,
                Direction = direction,
                Level     = level,
                IsVerified = false
            }, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    // ── Remove ────────────────────────────────────────────────────────────────

    public async Task RemoveUserSkillAsync(
        int userId, int skillId, SkillDirection direction,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.UserSkills
            .FirstOrDefaultAsync(us => us.UserId == userId
                                    && us.SkillId == skillId
                                    && us.Direction == direction, cancellationToken);
        if (entity is not null)
        {
            _db.UserSkills.Remove(entity);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    // ── Browse / Search ───────────────────────────────────────────────────────

    public async Task<(List<UserCardData> Items, int TotalCount)> SearchAsync(
        int         currentUserId,
        string?     query,
        string?     category,
        int?        skillId,
        SkillLevel? level,
        bool        verifiedOnly,
        bool        mutualOnly,
        int         page,
        int         pageSize,
        CancellationToken cancellationToken = default)
    {
        // What the current user NEEDS (i.e., skills they want to learn)
        var myNeedSkillIds = await _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == currentUserId && us.Direction == SkillDirection.Need)
            .Select(us => us.SkillId)
            .ToListAsync(cancellationToken);

        // What the current user OFFERS (to detect mutual matches)
        var myOfferSkillIds = await _db.UserSkills
            .AsNoTracking()
            .Where(us => us.UserId == currentUserId && us.Direction == SkillDirection.Offer)
            .Select(us => us.SkillId)
            .ToListAsync(cancellationToken);

        // Base query: users who have at least one Offer skill
        var usersQuery = _db.UserSkills
            .AsNoTracking()
            .Where(us => us.Direction == SkillDirection.Offer && us.UserId != currentUserId);

        // Text search on skill name
        if (!string.IsNullOrWhiteSpace(query))
            usersQuery = usersQuery.Where(us => us.Skill.Name.Contains(query));

        // Category filter
        if (!string.IsNullOrWhiteSpace(category))
            usersQuery = usersQuery.Where(us => us.Skill.Category == category);

        // Skill filter
        if (skillId.HasValue)
            usersQuery = usersQuery.Where(us => us.SkillId == skillId.Value);

        // Level filter
        if (level.HasValue)
            usersQuery = usersQuery.Where(us => us.Level == level.Value);

        // Verified filter
        if (verifiedOnly)
            usersQuery = usersQuery.Where(us => us.IsVerified);

        // Mutual filter: mentor must NEED something the current user OFFERS
        if (mutualOnly && myOfferSkillIds.Count > 0)
            usersQuery = usersQuery.Where(us =>
                _db.UserSkills.Any(x => x.UserId == us.UserId
                                     && x.Direction == SkillDirection.Need
                                     && myOfferSkillIds.Contains(x.SkillId)));

        // Distinct users
        var userIds = await usersQuery
            .Select(us => us.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        int total = userIds.Count;

        // Paginate
        var pagedIds = userIds.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        if (pagedIds.Count == 0)
            return (new List<UserCardData>(), total);

        // Fetch full user + skills data
        var users = await _db.Users
            .AsNoTracking()
            .Where(u => pagedIds.Contains(u.Id))
            .ToListAsync(cancellationToken);

        var allOffers = await _db.UserSkills
            .AsNoTracking()
            .Where(us => pagedIds.Contains(us.UserId) && us.Direction == SkillDirection.Offer)
            .Include(us => us.Skill)
            .ToListAsync(cancellationToken);

        // Mentor needs (for mutual detection)
        var mentorNeeds = await _db.UserSkills
            .AsNoTracking()
            .Where(us => pagedIds.Contains(us.UserId) && us.Direction == SkillDirection.Need)
            .Select(us => new { us.UserId, us.SkillId })
            .ToListAsync(cancellationToken);

        var results = pagedIds
            .Select(uid =>
            {
                var user    = users.First(u => u.Id == uid);
                var offered = allOffers
                    .Where(us => us.UserId == uid)
                    .Select(us => new UserSkillItem(us.SkillId, us.Skill.Name, us.Level, us.IsVerified))
                    .ToList();

                bool isMutual = myOfferSkillIds.Count > 0 &&
                                mentorNeeds.Any(mn => mn.UserId == uid
                                                   && myOfferSkillIds.Contains(mn.SkillId));

                return new UserCardData(
                    uid,
                    user.FullName,
                    user.Specialty,
                    user.TrustScore,
                    user.Availability,
                    isMutual,
                    offered
                );
            })
            .ToList();

        return (results, total);
    }
}
