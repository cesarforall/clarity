using Clarity.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Clarity.API.Data;

public class ApiDbContext : DbContext
{
    public ApiDbContext(DbContextOptions<ApiDbContext> options) : base(options)
    {
    }

    public DbSet<TimeTrackingEvent> Events { get; set; } = null!;
    public DbSet<UserEvent> UserEvents { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TimeTrackingEvent>(entity =>
        {
            entity.ToTable("events");
            entity.HasKey(e => e.EventId);
            entity.Property(e => e.EventId).HasMaxLength(50);
            entity.Property(e => e.EventType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Payload).IsRequired();
            entity.Property(e => e.DeviceId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Timestamp).IsRequired();
            
            entity.HasIndex(e => e.Timestamp).HasDatabaseName("IX_events_timestamp");
            entity.HasIndex(e => e.EventType).HasDatabaseName("IX_events_type");
            entity.HasIndex(e => e.SyncedAt).HasDatabaseName("IX_events_synced");
        });

        modelBuilder.Entity<UserEvent>(entity =>
        {
            entity.ToTable("user_events");
            entity.HasKey(e => new { e.UserId, e.EventId });
            entity.Property(e => e.UserId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EventId).HasMaxLength(50).IsRequired();
            
            entity.HasIndex(e => e.UserId).HasDatabaseName("IX_user_events_user");
        });
    }
}

public class UserEvent
{
    public string UserId { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
}
