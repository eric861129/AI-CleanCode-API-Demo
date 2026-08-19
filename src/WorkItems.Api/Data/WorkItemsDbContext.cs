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

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkItem>(entity =>
        {
            entity.ToTable("WorkItems");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(item => item.Priority).HasMaxLength(20).IsRequired();
            entity.Property(item => item.Status).HasMaxLength(20).IsRequired();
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
    }
}
