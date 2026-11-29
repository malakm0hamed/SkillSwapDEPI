using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkillSwap.Features.Matching.Models;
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
    }
}
