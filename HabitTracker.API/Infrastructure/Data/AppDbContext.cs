using HabitTracker.API.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.API.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Goal> Goals { get; set; } = null!;
        public DbSet<Habit> Habits { get; set; } = null!;
        public DbSet<ScorecardLog> ScorecardLogs { get; set; } = null!;
        public DbSet<JournalEntry> JournalEntries { get; set; } = null!;
        public DbSet<WhiteboardNote> WhiteboardNotes { get; set; } = null!;
        public DbSet<TaskItem> Tasks { get; set; } = null!;
        public DbSet<Challenge> Challenges { get; set; } = null!;
        public DbSet<ChallengeCheckin> ChallengeCheckins { get; set; } = null!;

        public DbSet<QuotexAccount> QuotexAccounts { get; set; } = null!;
        public DbSet<QuotexEntry> QuotexEntries { get; set; } = null!;

        public DbSet<UserSetting> UserSettings { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Goals
            modelBuilder.Entity<Goal>()
                .HasOne(g => g.User)
                .WithMany(u => u.Goals)
                .HasForeignKey(g => g.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Habits
            modelBuilder.Entity<Habit>()
                .HasOne(h => h.User)
                .WithMany(u => u.Habits)
                .HasForeignKey(h => h.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Habit>()
                .HasOne(h => h.Goal)
                .WithMany(g => g.Habits)
                .HasForeignKey(h => h.GoalId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Habit>()
                .HasOne(h => h.ReplacementHabit)
                .WithMany()
                .HasForeignKey(h => h.ReplacementHabitId)
                .OnDelete(DeleteBehavior.SetNull);

            // Tasks and challenges
            modelBuilder.Entity<TaskItem>().HasIndex(t => new { t.UserId, t.Date });

            modelBuilder.Entity<ChallengeCheckin>()
                .HasIndex(x => new { x.ChallengeId, x.Date })
                .IsUnique();

            // Quotex trading log
            modelBuilder.Entity<QuotexAccount>().HasIndex(a => a.UserId).IsUnique();
            modelBuilder.Entity<QuotexAccount>().Property(a => a.Invested).HasPrecision(18, 2);
            modelBuilder.Entity<QuotexAccount>().Property(a => a.StartingBalance).HasPrecision(18, 2);
            modelBuilder.Entity<QuotexAccount>().Property(a => a.DailyGoalPercent).HasPrecision(5, 2).HasDefaultValue(8m);
            modelBuilder.Entity<QuotexEntry>().HasIndex(e => new { e.UserId, e.Date });
            modelBuilder.Entity<QuotexEntry>().Property(e => e.Amount).HasPrecision(18, 2);

            modelBuilder.Entity<UserSetting>().Property(s => s.Key).HasMaxLength(60);
            modelBuilder.Entity<UserSetting>().HasIndex(s => new { s.UserId, s.Key }).IsUnique();

            // Logs
            modelBuilder.Entity<ScorecardLog>()
                .HasOne(s => s.Habit)
                .WithMany(h => h.Logs)
                .HasForeignKey(s => s.HabitId)
                .OnDelete(DeleteBehavior.Cascade);
                
            modelBuilder.Entity<ScorecardLog>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
