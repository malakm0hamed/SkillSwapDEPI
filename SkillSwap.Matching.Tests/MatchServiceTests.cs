using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkillSwap.Data;
using SkillSwap.Features.Matching.Models;
using SkillSwap.Features.Matching.Services;
using SkillSwap.Shared.Stubs;
using Xunit;

namespace SkillSwap.Matching.Tests;

/// <summary>
/// Unit tests for MatchService.CalculateScore and the static helper methods.
/// Uses EF Core In-Memory database to avoid requiring SQL Server.
/// </summary>
public class MatchServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly MatchService _svc;

    public MatchServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"MatchTests_{Guid.NewGuid()}")
            .Options;

        _db = new AppDbContext(options);

        // Run migrations-equivalent for in-memory (creates tables)
        _db.Database.EnsureCreated();

        _svc = new MatchService(_db, new StubCompletedSessionsProvider());
    }

    public void Dispose() => _db.Dispose();

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<ApplicationUser> CreateUserAsync(
        int id,
        decimal trustScore = 0m,
        string availability = "")
    {
        var user = new ApplicationUser
        {
            Id           = id,
            UserName     = $"user{id}@test.com",
            Email        = $"user{id}@test.com",
            NormalizedEmail = $"USER{id}@TEST.COM",
            NormalizedUserName = $"USER{id}@TEST.COM",
            FullName     = $"User {id}",
            TrustScore   = trustScore,
            Availability = availability,
            SecurityStamp = Guid.NewGuid().ToString()
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    private async Task<Skill> CreateSkillAsync(int id, string name = "C#", string category = "Dev")
    {
        var skill = new Skill { SkillId = id, Name = name, Category = category };
        _db.Skills.Add(skill);
        await _db.SaveChangesAsync();
        return skill;
    }

    private async Task AddUserSkillAsync(int userId, int skillId, SkillDirection dir, SkillLevel level, bool verified = false)
    {
        _db.UserSkills.Add(new UserSkill
        {
            UserId    = userId,
            SkillId   = skillId,
            Direction = dir,
            Level     = level,
            IsVerified = verified
        });
        await _db.SaveChangesAsync();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 1: No matching skill → score = 0 (excluded)
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task Score_IsZero_WhenNoMatchingSkill()
    {
        await CreateUserAsync(1); // learner
        await CreateUserAsync(2); // mentor

        var skill1 = await CreateSkillAsync(1, "C#");
        var skill2 = await CreateSkillAsync(2, "Python");

        // Learner needs C#, mentor offers Python only → no overlap
        await AddUserSkillAsync(1, skill1.SkillId, SkillDirection.Need,  SkillLevel.Beginner);
        await AddUserSkillAsync(2, skill2.SkillId, SkillDirection.Offer, SkillLevel.Advanced);

        int score = _svc.CalculateScore(learnerId: 1, mentorId: 2);

        Assert.Equal(0, score);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 2: Self-recommendation excluded (CalculateScore returns 0 for self)
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task Score_IsMeaningful_ButGetRecommendations_ExcludesSelf()
    {
        await CreateUserAsync(10);
        var skill = await CreateSkillAsync(10, "SQL");
        await AddUserSkillAsync(10, skill.SkillId, SkillDirection.Need,  SkillLevel.Beginner);
        await AddUserSkillAsync(10, skill.SkillId, SkillDirection.Offer, SkillLevel.Advanced);

        // Self-match via GetRecommendationsAsync
        var matches = await _svc.GetRecommendationsAsync(10);

        Assert.DoesNotContain(matches, m => m.MentorId == 10);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 3: Mutual match scores higher than non-mutual (same other factors)
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task Score_MutualHigherThanNonMutual()
    {
        // Both learner & mentor
        await CreateUserAsync(20, availability: "Mon-Evening");
        await CreateUserAsync(21, availability: "Mon-Evening"); // mutual
        await CreateUserAsync(22, availability: "Mon-Evening"); // non-mutual

        var skA = await CreateSkillAsync(20, "React");
        var skB = await CreateSkillAsync(21, "Git");

        // Learner needs React, offers Git
        await AddUserSkillAsync(20, skA.SkillId, SkillDirection.Need,  SkillLevel.Beginner);
        await AddUserSkillAsync(20, skB.SkillId, SkillDirection.Offer, SkillLevel.Intermediate);

        // Mentor21 offers React AND needs Git → mutual
        await AddUserSkillAsync(21, skA.SkillId, SkillDirection.Offer, SkillLevel.Intermediate);
        await AddUserSkillAsync(21, skB.SkillId, SkillDirection.Need,  SkillLevel.Beginner);

        // Mentor22 offers React, does NOT need Git → non-mutual
        await AddUserSkillAsync(22, skA.SkillId, SkillDirection.Offer, SkillLevel.Intermediate);

        int mutualScore    = _svc.CalculateScore(learnerId: 20, mentorId: 21);
        int nonMutualScore = _svc.CalculateScore(learnerId: 20, mentorId: 22);

        Assert.True(mutualScore > nonMutualScore,
            $"Mutual ({mutualScore}) should exceed non-mutual ({nonMutualScore}).");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 4: New mentor (< 3 sessions) → TrustFactor = 0.5 (neutral / IsNew)
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void TrustFactor_IsNeutral_ForNewMentor()
    {
        // StubCompletedSessionsProvider always returns 0 → isNew = true
        double trust = MatchService.CalculateTrustFactor(trustScore: 0m, completedCount: 0);

        Assert.Equal(0.5, trust);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 5: LevelFit — various gaps
    // ─────────────────────────────────────────────────────────────────────────
    [Theory]
    [InlineData(SkillLevel.Advanced,     SkillLevel.Beginner,     0.7)]   // gap=2 (overqualified)
    [InlineData(SkillLevel.Intermediate, SkillLevel.Intermediate, 1.0)]   // gap=0 (exact)
    [InlineData(SkillLevel.Advanced,     SkillLevel.Intermediate, 1.0)]   // gap=1 (slightly over)
    [InlineData(SkillLevel.Beginner,     SkillLevel.Intermediate, 0.5)]   // gap=-1 (slightly under)
    [InlineData(SkillLevel.Beginner,     SkillLevel.Advanced,     0.2)]   // gap=-2 (way under)
    public void LevelFit_ReturnsExpectedValue(SkillLevel mentorLevel, SkillLevel desiredLevel, double expected)
    {
        double actual = MatchService.CalculateLevelFit(mentorLevel, desiredLevel);

        Assert.Equal(expected, actual, precision: 5);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 6: Availability — overlap calculation
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Availability_HalfOverlap_ReturnsCorrectRatio()
    {
        var learner = MatchService.ParseSlots("Mon-Evening,Wed-Evening,Sat-Morning");
        var mentor  = MatchService.ParseSlots("Mon-Evening,Sat-Morning,Thu-Evening");

        double avail = MatchService.CalculateAvailability(learner, mentor);

        // Overlap: Mon-Evening, Sat-Morning = 2 out of learner's 3
        Assert.Equal(2.0 / 3.0, avail, precision: 5);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 7: Empty availability → 0.5 (neutral)
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Availability_EmptySlots_ReturnsNeutral()
    {
        var empty  = MatchService.ParseSlots("");
        var normal = MatchService.ParseSlots("Mon-Evening");

        double a1 = MatchService.CalculateAvailability(empty,  normal);
        double a2 = MatchService.CalculateAvailability(normal, empty);

        Assert.Equal(0.5, a1);
        Assert.Equal(0.5, a2);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test 8: Score clamped to [0..100]
    // ─────────────────────────────────────────────────────────────────────────
    [Fact]
    public async Task Score_IsClampedBetween0And100()
    {
        await CreateUserAsync(30, trustScore: 5m, availability: "Mon-Evening,Wed-Evening");
        await CreateUserAsync(31, trustScore: 5m, availability: "Mon-Evening,Wed-Evening");

        var skC = await CreateSkillAsync(30, "Docker");
        await AddUserSkillAsync(30, skC.SkillId, SkillDirection.Need,  SkillLevel.Beginner);
        await AddUserSkillAsync(30, skC.SkillId, SkillDirection.Offer, SkillLevel.Advanced);  // also offer to test mutual
        await AddUserSkillAsync(31, skC.SkillId, SkillDirection.Offer, SkillLevel.Advanced);
        await AddUserSkillAsync(31, skC.SkillId, SkillDirection.Need,  SkillLevel.Beginner);

        int score = _svc.CalculateScore(learnerId: 30, mentorId: 31);

        Assert.InRange(score, 0, 100);
    }
}
