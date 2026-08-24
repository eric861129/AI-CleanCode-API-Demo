using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Models;

namespace WorkItems.Api.Data;

/// <summary>
/// 提供 Work Item API 的 SQLite 資料存取。
/// </summary>
public sealed class WorkItemsDbContext(DbContextOptions<WorkItemsDbContext> options) : DbContext(options)
{
    /// <summary>
    /// 取得工作項目集合。
    /// </summary>
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();

    /// <summary>
    /// 取得通知 Outbox 集合。
    /// </summary>
    public DbSet<NotificationOutbox> NotificationOutboxes => Set<NotificationOutbox>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkItem>(entity =>
        {
            entity.ToTable("WorkItems");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Priority).HasMaxLength(20).IsRequired();
            entity.Property(item => item.Status).HasMaxLength(20).IsRequired();
            entity.Property(item => item.ConcurrencyToken).IsConcurrencyToken();
            entity.Property(item => item.Assignee).HasMaxLength(200);
            entity.Property(item => item.DueAtUtc)
                .HasConversion(
                    value => value.ToUnixTimeMilliseconds(),
                    value => DateTimeOffset.FromUnixTimeMilliseconds(value));
            entity.Property(item => item.CreatedAtUtc)
                .HasConversion(
                    value => value.ToUnixTimeMilliseconds(),
                    value => DateTimeOffset.FromUnixTimeMilliseconds(value));
        });

        modelBuilder.Entity<NotificationOutbox>(entity =>
        {
            entity.ToTable("NotificationOutboxes");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.NotificationKind).HasMaxLength(20).IsRequired();
            entity.Property(message => message.IdempotencyKey).HasMaxLength(100).IsRequired();
            entity.Property(message => message.Status).HasMaxLength(20).IsRequired();
            entity.Property(message => message.CreatedAtUtc)
                .HasConversion(
                    value => value.ToUnixTimeMilliseconds(),
                    value => DateTimeOffset.FromUnixTimeMilliseconds(value));
            entity.Property(message => message.LeaseExpiresAtUtc)
                .HasConversion(
                    value => value.HasValue
                        ? value.Value.ToUnixTimeMilliseconds()
                        : (long?)null,
                    value => value.HasValue
                        ? DateTimeOffset.FromUnixTimeMilliseconds(value.Value)
                        : null);
            entity.Property(message => message.NextAttemptAtUtc)
                .HasConversion(
                    value => value.HasValue
                        ? value.Value.ToUnixTimeMilliseconds()
                        : (long?)null,
                    value => value.HasValue
                        ? DateTimeOffset.FromUnixTimeMilliseconds(value.Value)
                        : null);
            entity.Property(message => message.SentAtUtc)
                .HasConversion(
                    value => value.HasValue
                        ? value.Value.ToUnixTimeMilliseconds()
                        : (long?)null,
                    value => value.HasValue
                        ? DateTimeOffset.FromUnixTimeMilliseconds(value.Value)
                        : null);
            entity.HasOne<WorkItem>()
                .WithMany()
                .HasForeignKey(message => message.WorkItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
