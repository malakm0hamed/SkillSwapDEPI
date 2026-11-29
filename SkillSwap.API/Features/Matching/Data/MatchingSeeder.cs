using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkillSwap.Data;
using SkillSwap.Features.Matching.Models;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Features.Matching.Data;

/// <summary>
/// Seeds development data: ~30 skills and 10 demo users with varied offer/need combinations
/// so that mutual matches AND one-way matches exist with visible score variety.
/// Runs only in Development and is idempotent (checks before inserting).
/// </summary>
public static class MatchingSeeder
{
    private const string DemoPassword = "Test@12345";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db          = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Apply pending migrations
        await db.Database.MigrateAsync();

        await SeedSkillsAsync(db);
        await SeedUsersAsync(db, userManager);
    }

    // ── Skills ────────────────────────────────────────────────────────────────

    private static async Task SeedSkillsAsync(AppDbContext db)
    {
        if (await db.Skills.AnyAsync()) return;

        var skills = new[]
        {
            // Development
            ("C#",          "Development"),
            ("SQL",         "Development"),
            ("Python",      "Development"),
            ("JavaScript",  "Development"),
            ("React",       "Development"),
            ("ASP.NET Core","Development"),
            ("Git",         "Development"),
            ("TypeScript",  "Development"),
            ("Docker",      "Development"),
            ("Linux",       "Development"),

            // Design
            ("UI/UX Design","Design"),
            ("Figma",       "Design"),
            ("Photoshop",   "Design"),
            ("Illustrator", "Design"),

            // Languages
            ("English",     "Languages"),
            ("German",      "Languages"),
            ("French",      "Languages"),
            ("Arabic",      "Languages"),

            // Business
            ("Excel",           "Business"),
            ("Marketing",       "Business"),
            ("Public Speaking", "Business"),
            ("Project Management", "Business"),
            ("Data Analysis",   "Business"),

            // Music & Creative
            ("Guitar",         "Music"),
            ("Piano",          "Music"),
            ("Video Editing",  "Creative"),
            ("Photography",    "Creative"),

            // Science / Math
            ("Calculus",       "Math & Science"),
            ("Statistics",     "Math & Science"),
            ("Machine Learning","Math & Science"),
        };

        var entities = skills.Select(s => new Skill { Name = s.Item1, Category = s.Item2 }).ToList();
        await db.Skills.AddRangeAsync(entities);
        await db.SaveChangesAsync();
    }

    // ── Users ─────────────────────────────────────────────────────────────────

    private static async Task SeedUsersAsync(AppDbContext db, UserManager<ApplicationUser> um)
    {
        if (await db.Users.AnyAsync()) return;

        // Helper: get skill ID by name (relies on skills being seeded already)
        async Task<int> Sk(string name) =>
            (await db.Skills.Where(s => s.Name == name).Select(s => s.SkillId).FirstAsync());

        // Define 10 demo users
        var users = new[]
        {
            new DemoUser("sara.ali@demo.com", "Sara Ali",
                Specialty: "Full-Stack Developer",
                TrustScore: 4.8m,
                Availability: "Mon-Evening,Wed-Evening,Sat-Morning",
                Offers: new[] { ("C#", SkillLevel.Advanced, true), ("ASP.NET Core", SkillLevel.Advanced, true), ("SQL", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("UI/UX Design", SkillLevel.Beginner), ("Figma", SkillLevel.Beginner) }),

            new DemoUser("omar.khaled@demo.com", "Omar Khaled",
                Specialty: "UI/UX Designer",
                TrustScore: 4.5m,
                Availability: "Mon-Evening,Thu-Evening,Fri-Morning",
                Offers: new[] { ("UI/UX Design", SkillLevel.Advanced, true), ("Figma", SkillLevel.Advanced, false), ("Photoshop", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("C#", SkillLevel.Beginner), ("Python", SkillLevel.Beginner) }),

            new DemoUser("nour.hassan@demo.com", "Nour Hassan",
                Specialty: "Data Scientist",
                TrustScore: 3.9m,
                Availability: "Tue-Evening,Sat-Morning,Sun-Evening",
                Offers: new[] { ("Python", SkillLevel.Advanced, false), ("Machine Learning", SkillLevel.Intermediate, false), ("Statistics", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("React", SkillLevel.Beginner), ("JavaScript", SkillLevel.Beginner) }),

            new DemoUser("ahmed.mohamed@demo.com", "Ahmed Mohamed",
                Specialty: "Frontend Developer",
                TrustScore: 4.2m,
                Availability: "Mon-Evening,Wed-Evening,Fri-Evening",
                Offers: new[] { ("React", SkillLevel.Advanced, false), ("JavaScript", SkillLevel.Advanced, false), ("TypeScript", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("Python", SkillLevel.Intermediate), ("Machine Learning", SkillLevel.Beginner) }),

            new DemoUser("layla.ibrahim@demo.com", "Layla Ibrahim",
                Specialty: "DevOps Engineer",
                TrustScore: 0m,  // New user
                Availability: "Wed-Evening,Thu-Evening",
                Offers: new[] { ("Docker", SkillLevel.Advanced, false), ("Linux", SkillLevel.Advanced, false), ("Git", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("Public Speaking", SkillLevel.Beginner), ("Marketing", SkillLevel.Beginner) }),

            new DemoUser("karim.farouk@demo.com", "Karim Farouk",
                Specialty: "Business Analyst",
                TrustScore: 3.5m,
                Availability: "Mon-Evening,Sat-Morning",
                Offers: new[] { ("Excel", SkillLevel.Advanced, false), ("Data Analysis", SkillLevel.Advanced, false), ("Project Management", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("SQL", SkillLevel.Intermediate), ("Python", SkillLevel.Beginner) }),

            new DemoUser("mona.samy@demo.com", "Mona Samy",
                Specialty: "Marketing Specialist",
                TrustScore: 0m,  // New user
                Availability: "Tue-Morning,Thu-Evening,Sat-Morning",
                Offers: new[] { ("Marketing", SkillLevel.Advanced, false), ("Public Speaking", SkillLevel.Advanced, false), ("Photography", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("Excel", SkillLevel.Beginner), ("Data Analysis", SkillLevel.Beginner) }),

            new DemoUser("youssef.tarek@demo.com", "Youssef Tarek",
                Specialty: "Creative Director",
                TrustScore: 4.7m,
                Availability: "Mon-Evening,Wed-Evening,Fri-Evening,Sat-Morning",
                Offers: new[] { ("Video Editing", SkillLevel.Advanced, false), ("Photoshop", SkillLevel.Advanced, false), ("Illustrator", SkillLevel.Advanced, false) },
                Needs:  new[] { ("Git", SkillLevel.Beginner), ("TypeScript", SkillLevel.Beginner) }),

            new DemoUser("dina.ramadan@demo.com", "Dina Ramadan",
                Specialty: "Language Teacher",
                TrustScore: 4.0m,
                Availability: "Mon-Morning,Wed-Morning,Sat-Evening",
                Offers: new[] { ("English", SkillLevel.Advanced, true), ("French", SkillLevel.Intermediate, false), ("German", SkillLevel.Beginner, false) },
                Needs:  new[] { ("C#", SkillLevel.Beginner), ("SQL", SkillLevel.Beginner) }),

            new DemoUser("hany.fouad@demo.com", "Hany Fouad",
                Specialty: "Music Educator",
                TrustScore: 0m,  // New user
                Availability: "Thu-Evening,Fri-Evening,Sun-Morning",
                Offers: new[] { ("Guitar", SkillLevel.Advanced, false), ("Piano", SkillLevel.Intermediate, false), ("Calculus", SkillLevel.Intermediate, false) },
                Needs:  new[] { ("Video Editing", SkillLevel.Beginner), ("Photoshop", SkillLevel.Beginner) }),
        };

        foreach (var demo in users)
        {
            var user = new ApplicationUser
            {
                UserName      = demo.Email,
                Email         = demo.Email,
                EmailConfirmed = true,
                FullName      = demo.Name,
                Specialty     = demo.Specialty,
                TrustScore    = demo.TrustScore,
                Availability  = demo.Availability,
                CreatedAt     = DateTime.UtcNow,
            };

            var result = await um.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
                throw new Exception($"Failed to create user {demo.Email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

            // Add Offer skills
            foreach (var (skillName, level, verified) in demo.Offers)
            {
                int sId = await Sk(skillName);
                await db.UserSkills.AddAsync(new UserSkill
                {
                    UserId    = user.Id,
                    SkillId   = sId,
                    Direction = SkillDirection.Offer,
                    Level     = level,
                    IsVerified = verified
                });
            }

            // Add Need skills
            foreach (var (skillName, level) in demo.Needs)
            {
                int sId = await Sk(skillName);
                await db.UserSkills.AddAsync(new UserSkill
                {
                    UserId    = user.Id,
                    SkillId   = sId,
                    Direction = SkillDirection.Need,
                    Level     = level,
                    IsVerified = false
                });
            }

            await db.SaveChangesAsync();
        }
    }

    // ── Helper record ──────────────────────────────────────────────────────────

    private record DemoUser(
        string Email,
        string Name,
        string Specialty,
        decimal TrustScore,
        string Availability,
        (string Name, SkillLevel Level, bool Verified)[] Offers,
        (string Name, SkillLevel Level)[] Needs
    );
}
