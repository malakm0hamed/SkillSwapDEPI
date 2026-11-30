using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SkillSwap.Data;
using SkillSwap.Features.Learning.Models;

namespace SkillSwap.Features.Learning.Data;

// Development fixtures only. No sessions, reviews, or wallet entries are created.
public static class LearningSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        if (!services.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
            return;

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Do not modify or supplement an existing set of learning plans.
        if (await db.LearningPlans.AnyAsync()) return;

        var fixtures = new[]
        {
            (Mentor: "sara.ali@demo.com", Learner: "omar.khaled@demo.com", Skill: "C#", Goal: "Learn C# and OOP fundamentals", Status: LearningPlanStatus.Draft),
            (Mentor: "nour.hassan@demo.com", Learner: "ahmed.mohamed@demo.com", Skill: "Python", Goal: "Learn Python for data analysis", Status: LearningPlanStatus.Approved),
            (Mentor: "omar.khaled@demo.com", Learner: "sara.ali@demo.com", Skill: "Figma", Goal: "Design a mobile application using Figma", Status: LearningPlanStatus.Completed),
            (Mentor: "sara.ali@demo.com", Learner: "karim.farouk@demo.com", Skill: "SQL", Goal: "Learn SQL queries and database fundamentals", Status: LearningPlanStatus.Draft),
            (Mentor: "sara.ali@demo.com", Learner: "dina.ramadan@demo.com", Skill: "C#", Goal: "Practice C# programming basics", Status: LearningPlanStatus.Cancelled)
        };

        var plans = new List<LearningPlan>();
        foreach (var fixture in fixtures)
        {
            var mentor = await db.Users.SingleOrDefaultAsync(u => u.Email == fixture.Mentor);
            var learner = await db.Users.SingleOrDefaultAsync(u => u.Email == fixture.Learner);
            var skill = await db.Skills.SingleOrDefaultAsync(s => s.Name == fixture.Skill);
            // MatchingSeeder may skip demo users in a database with existing users.
            // Skip all fixtures if prerequisites are incomplete.
            if (mentor is null || learner is null || skill is null)
                return;

            plans.Add(new LearningPlan
            {
                MentorId = mentor.Id,
                LearnerId = learner.Id,
                SkillId = skill.SkillId,
                Goal = fixture.Goal,
                Status = fixture.Status,
                CreatedAt = DateTime.UtcNow
            });
        }

        db.LearningPlans.AddRange(plans);
        await db.SaveChangesAsync();
    }
}
