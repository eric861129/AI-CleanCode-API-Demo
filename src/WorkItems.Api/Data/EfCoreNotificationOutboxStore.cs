using Microsoft.EntityFrameworkCore;
using WorkItems.NotificationDelivery;

namespace WorkItems.Api.Data;

/// <summary>
/// 使用 SQLite 條件更新實作通知 Outbox 的 Atomic Claim、ACK 與 Retry 操作。
/// </summary>
public sealed class EfCoreNotificationOutboxStore(WorkItemsDbContext database)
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
    public async Task<ClaimedNotification?> TryClaimAsync(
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

        if (claimed == 0)
        {
            return null;
        }

        var message = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(
                candidate => candidate.Id == messageId &&
                    candidate.LeaseToken == leaseToken,
                cancellationToken);
        var workItem = await database.WorkItems
            .AsNoTracking()
            .Where(candidate => candidate.Id == message.WorkItemId)
            .Select(candidate => new NotificationWorkItem(candidate.Id, candidate.Title))
            .SingleAsync(cancellationToken);

        return new ClaimedNotification(
            message.Id,
            message.WorkItemId,
            message.NotificationKind,
            message.IdempotencyKey,
            message.AttemptCount,
            workItem);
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
