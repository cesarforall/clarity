using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.Core.Data;

public class ClarityDbContext : DbContext
{
    public ClarityDbContext(DbContextOptions<ClarityDbContext> options) : base(options)
    {
    }

    public DbSet<TimeTrackingEvent> TimeTrackingEvents { get; set; }
    public DbSet<Project> Projects { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<TaskTag> TaskTags { get; set; }
    public DbSet<PomodoroConfig> PomodoroConfigs { get; set; }
    public DbSet<TasksView> TasksViews { get; set; }
    public DbSet<SyncState> SyncStates { get; set; }
    public DbSet<SyncAttempt> SyncAttempts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // TimeTrackingEvent configuration
        modelBuilder.Entity<TimeTrackingEvent>(entity =>
        {
            entity.HasKey(e => e.EventId);
            entity.Property(e => e.EventType).IsRequired();
            entity.Property(e => e.Payload).IsRequired();
            entity.Property(e => e.DeviceId).IsRequired();
            entity.Property(e => e.Timestamp).IsRequired();

            // Indexes
            entity.HasIndex(e => e.SyncedAt).HasDatabaseName("IX_events_synced");
            entity.HasIndex(e => e.Timestamp).HasDatabaseName("IX_events_timestamp");
            entity.HasIndex(e => e.EventType).HasDatabaseName("IX_events_type");
        });

        // Project configuration
        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.ProjectId);
            entity.Property(e => e.Name).IsRequired();
            entity.Property(e => e.Level).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();

            // Self-referencing relationship
            entity.HasOne(e => e.Parent)
                .WithMany(e => e.Children)
                .HasForeignKey(e => e.ParentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Index
            entity.HasIndex(e => e.ParentId).HasDatabaseName("IX_projects_parent");
        });

        // Tag configuration
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasKey(e => e.TagId);
            entity.Property(e => e.Name).IsRequired();
            entity.Property(e => e.Color).IsRequired();

            // Unique constraint
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // TaskTag configuration (composite key)
        modelBuilder.Entity<TaskTag>(entity =>
        {
            entity.HasKey(e => new { e.TaskId, e.TagId });

            entity.Property(e => e.TaskId).IsRequired();
            entity.Property(e => e.TagId).IsRequired();

            entity.HasOne(e => e.Tag)
                .WithMany(t => t.TaskTags)
                .HasForeignKey(e => e.TagId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // PomodoroConfig configuration
        modelBuilder.Entity<PomodoroConfig>(entity =>
        {
            entity.HasKey(e => e.ConfigId);
            entity.Property(e => e.WorkDuration).IsRequired();
            entity.Property(e => e.ShortBreak).IsRequired();
            entity.Property(e => e.LongBreak).IsRequired();
            entity.Property(e => e.SessionsUntilLong).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
        });

        // TasksView configuration
        modelBuilder.Entity<TasksView>(entity =>
        {
            entity.HasKey(e => e.TaskId);
            entity.Property(e => e.TotalDuration).IsRequired();
            entity.Property(e => e.LastModified).IsRequired();
            entity.Property(e => e.Status).IsRequired();

            // Configure TagIds as JSON
            entity.Property(e => e.TagIds)
                .HasConversion(
                    v => string.Join(',', v),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList())
                .HasColumnType("TEXT");

            // Indexes
            entity.HasIndex(e => e.ProjectId).HasDatabaseName("IX_tasksview_project");
            entity.HasIndex(e => e.LastModified).HasDatabaseName("IX_tasksview_lastmodified");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_tasksview_status");
        });

        // SyncState configuration
        modelBuilder.Entity<SyncState>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.LastSyncStatus).IsRequired();
        });

        // SyncAttempt configuration
        modelBuilder.Entity<SyncAttempt>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventId).IsRequired();
            entity.Property(e => e.AttemptCount).IsRequired();
            entity.Property(e => e.LastAttempt).IsRequired();

            // Foreign key relationship
            entity.HasOne(e => e.Event)
                .WithMany()
                .HasForeignKey(e => e.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            // Index
            entity.HasIndex(e => e.EventId).HasDatabaseName("IX_syncattempts_event");
            entity.HasIndex(e => e.NextRetry).HasDatabaseName("IX_syncattempts_nextretry");
        });
    }
}
