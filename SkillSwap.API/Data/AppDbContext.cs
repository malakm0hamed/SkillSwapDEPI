using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkillSwap.Features.Matching.Models;
using SkillSwap.Features.Learning.Models;
using SkillSwap.Features.Reviews.Models;
using SkillSwap.Shared.Stubs;

namespace SkillSwap.Data;

// INTEGRATION NOTE: When merging, combine this with the team's shared AppDbContext.
// The other members (Auth, Sessions, Wallet, Learning Plans) will add their own
// DbSets here. Keep the Skill / UserSkill configuration blocks as-is.
public class AppDbContext : IdentityDbContext<ApplicationUser, Microsoft.AspNetCore.Identity.IdentityRole<int>, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Skill>     Skills     { get; set; }
    public DbSet<UserSkill> UserSkills { get; set; }

    // Learning & Reviews - Member 5
    public DbSet<LearningPlan> LearningPlans { get; set; } = null!;
    public DbSet<Deliverable> Deliverables { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── Skill ──────────────────────────────────────────────────────────────
        builder.Entity<Skill>(e =>
        {
            e.ToTable("Skills");
            e.HasKey(s => s.SkillId);
            e.Property(s => s.Name).HasMaxLength(100).IsRequired();
            e.Property(s => s.Category).HasMaxLength(60).IsRequired();
            e.HasIndex(s => s.Name).IsUnique();
        });

        // ── UserSkill ──────────────────────────────────────────────────────────
        builder.Entity<UserSkill>(e =>
        {
            e.ToTable("UserSkills");

            // Composite PK: (UserId, SkillId, Direction)
            e.HasKey(us => new { us.UserId, us.SkillId, us.Direction });

            // Store enums as tinyint
            e.Property(us => us.Direction)
             .HasColumnType("tinyint")
             .HasConversion<byte>();

            e.Property(us => us.Level)
             .HasColumnType("tinyint")
             .HasConversion<byte>();

            e.Property(us => us.IsVerified).HasDefaultValue(false);

            // Index for matching queries
            e.HasIndex(us => new { us.SkillId, us.Direction, us.Level });

            // Relationships
            e.HasOne(us => us.Skill)
             .WithMany(s => s.UserSkills)
             .HasForeignKey(us => us.SkillId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(us => us.User)
             .WithMany(u => u.UserSkills)
             .HasForeignKey(us => us.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── ApplicationUser ────────────────────────────────────────────────────
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(120).IsRequired();
            e.Property(u => u.Specialty).HasMaxLength(100);
            e.Property(u => u.GitHubUrl).HasMaxLength(300);
            e.Property(u => u.PortfolioUrl).HasMaxLength(300);
            e.Property(u => u.TrustScore).HasColumnType("decimal(5,2)").HasDefaultValue(0m);
            e.Property(u => u.Availability).HasMaxLength(500).HasDefaultValue("");
            e.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        // LearningPlan - Member 5
        builder.Entity<LearningPlan>(e =>
        {
            e.ToTable("LearningPlans");

            e.HasKey(p => p.PlanId);

            e.Property(p => p.Goal)
                .HasMaxLength(500)
                .IsRequired();

            e.Property(p => p.Status)
                .HasColumnType("tinyint")
                .HasConversion<byte>();

            e.Property(p => p.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            e.HasOne(p => p.Mentor)
                .WithMany()
                .HasForeignKey(p => p.MentorId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(p => p.Learner)
                .WithMany()
                .HasForeignKey(p => p.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(p => p.Skill)
                .WithMany()
                .HasForeignKey(p => p.SkillId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Deliverable - Member 5
        builder.Entity<Deliverable>(e =>
        {
            e.ToTable("Deliverables");

            e.HasKey(d => d.DeliverableId);

            e.Property(d => d.Url)
                .HasMaxLength(500);

            e.Property(d => d.Note)
                .HasMaxLength(500);

            e.Property(d => d.SubmittedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            e.HasIndex(d => d.SessionId);

            // Session relationship pending Member 3 integration.
        });

        // Review - Member 5
        builder.Entity<Review>(e =>
        {
            e.ToTable("Reviews");

            e.HasKey(r => r.ReviewId);

            e.Property(r => r.Rating)
                .HasPrecision(3, 2);

            e.Property(r => r.Comment)
                .HasMaxLength(1000)
                .IsRequired();

            e.Property(r => r.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            e.HasOne(r => r.Reviewer)
                .WithMany()
                .HasForeignKey(r => r.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(r => new
            {
                r.SessionId,
                r.ReviewerId
            }).IsUnique();

            // Session relationship pending Member 3 integration.
        });
    }
}
