using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Data;
using WorkItems.Api.UseCases.NotificationDelivery;

namespace WorkItems.Api.Persistence;

/// <summary>
/// 使用既有 Outbox 重新排定人工要求重試的逾期通知。
/// </summary>
public sealed class EfCoreOverdueNotificationRetryScheduler(
    WorkItemsDbContext database,
    TimeProvider timeProvider) : IOverdueNotificationRetryScheduler
{
    /// <inheritdoc />
    public async Task<OverdueNotificationRetryScheduleResult> ScheduleAsync(
        Guid workItemId,
        CancellationToken cancellationToken)
    {
        var workItemStatus = await database.WorkItems
            .AsNoTracking()
            .Where(workItem => workItem.Id == workItemId)
            .Select(workItem => workItem.Status)
            .SingleOrDefaultAsync(cancellationToken);

        if (workItemStatus is null)
        {
            return OverdueNotificationRetryScheduleResult.WorkItemNotFound;
        }

        if (workItemStatus != "Overdue")
        {
            return OverdueNotificationRetryScheduleResult.WorkItemNotOverdue;
        }

        var currentUtc = timeProvider.GetUtcNow();
        var pendingNotificationId = await database.NotificationOutboxes
            .AsNoTracking()
            .Where(message =>
                message.WorkItemId == workItemId &&
                message.Status == "Pending" &&
                (message.LeaseToken == null || message.LeaseExpiresAtUtc <= currentUtc))
            .OrderBy(message => message.CreatedAtUtc)
            .ThenBy(message => message.Id)
            .Select(message => (Guid?)message.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (pendingNotificationId is null)
        {
            return OverdueNotificationRetryScheduleResult.NoPendingNotification;
        }

        var updatedCount = await database.NotificationOutboxes
            .Where(message =>
                message.Id == pendingNotificationId.Value &&
                message.Status == "Pending" &&
                (message.LeaseToken == null || message.LeaseExpiresAtUtc <= currentUtc))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.NextAttemptAtUtc, currentUtc)
                    .SetProperty(message => message.LeaseToken, (Guid?)null)
                    .SetProperty(message => message.LeaseExpiresAtUtc, (DateTimeOffset?)null),
                cancellationToken);

        return updatedCount == 1
            ? OverdueNotificationRetryScheduleResult.Accepted
            : OverdueNotificationRetryScheduleResult.NoPendingNotification;
    }
}
