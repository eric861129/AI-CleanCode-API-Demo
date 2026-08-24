using Microsoft.EntityFrameworkCore;
using WorkItems.NotificationDelivery;

namespace WorkItems.Api.Data;

/// <summary>
/// 使用 SQLite 原子條件更新實作通知傳送所需的 Outbox 資料操作。
/// </summary>
public sealed class EfNotificationOutboxStore(WorkItemsDbContext database)
    : INotificationOutboxStore
{
    /// <inheritdoc />
    public async Task<Guid[]> FindEligibleMessageIdsAsync(
        DateTimeOffset scanUtc,
        CancellationToken cancellationToken)
    {
        return await database.NotificationOutboxes
            .AsNoTracking()
            .Where(message =>
                message.Status == "Pending" &&
                message.NextAttemptAtUtc <= scanUtc &&
                (message.LeaseToken == null || message.LeaseExpiresAtUtc <= scanUtc))
            .OrderBy(message => message.CreatedAtUtc)
            .ThenBy(message => message.Id)
            .Select(message => message.Id)
            .ToArrayAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> TryClaimAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset claimUtc,
        DateTimeOffset leaseExpiresAtUtc,
        CancellationToken cancellationToken)
    {
        var claimed = await database.NotificationOutboxes
            .Where(message =>
                message.Id == messageId &&
                message.Status == "Pending" &&
                message.NextAttemptAtUtc <= claimUtc &&
                (message.LeaseToken == null || message.LeaseExpiresAtUtc <= claimUtc))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.LeaseToken, leaseToken)
                    .SetProperty(message => message.LeaseExpiresAtUtc, leaseExpiresAtUtc)
                    .SetProperty(
                        message => message.AttemptCount,
                        message => message.AttemptCount + 1),
                cancellationToken);

        return claimed > 0;
    }

    /// <inheritdoc />
    public async Task<ClaimedNotification> GetClaimedNotificationAsync(
        Guid messageId,
        Guid leaseToken,
        CancellationToken cancellationToken)
    {
        var message = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(
                candidate => candidate.Id == messageId &&
                    candidate.LeaseToken == leaseToken,
                cancellationToken);
        var workItem = await database.WorkItems
            .AsNoTracking()
            .SingleAsync(
                candidate => candidate.Id == message.WorkItemId,
                cancellationToken);

        return new ClaimedNotification(
            message.WorkItemId,
            message.NotificationKind,
            message.IdempotencyKey,
            message.AttemptCount,
            new NotificationWorkItem(workItem.Id, workItem.Title));
    }

    /// <inheritdoc />
    public async Task MarkSentAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset sentAtUtc,
        CancellationToken cancellationToken)
    {
        await database.NotificationOutboxes
            .Where(message =>
                message.Id == messageId &&
                message.Status == "Pending" &&
                message.LeaseToken == leaseToken)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Status, "Sent")
                    .SetProperty(message => message.SentAtUtc, sentAtUtc)
                    .SetProperty(message => message.LeaseToken, (Guid?)null)
                    .SetProperty(message => message.LeaseExpiresAtUtc, (DateTimeOffset?)null),
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task ScheduleRetryAsync(
        Guid messageId,
        Guid leaseToken,
        DateTimeOffset nextAttemptAtUtc,
        CancellationToken cancellationToken)
    {
        await database.NotificationOutboxes
            .Where(message =>
                message.Id == messageId &&
                message.Status == "Pending" &&
                message.LeaseToken == leaseToken)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.NextAttemptAtUtc, nextAttemptAtUtc)
                    .SetProperty(message => message.LeaseToken, (Guid?)null)
                    .SetProperty(message => message.LeaseExpiresAtUtc, (DateTimeOffset?)null),
                cancellationToken);
    }
}
