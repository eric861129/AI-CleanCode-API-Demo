using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.NotificationDelivery;

namespace WorkItems.Api.Persistence;

/// <summary>
/// 使用 SQLite 原子條件更新取得短期 Lease，並在交易外傳送通知。
/// </summary>
public sealed class EfCoreNotificationOutboxDispatcher(
    WorkItemsDbContext database,
    IWorkItemNotificationSender notificationSender,
    TimeProvider timeProvider,
    NotificationDispatchPolicy dispatchPolicy,
    IOptions<NotificationRetryOptions> retryOptions) : INotificationOutboxDispatcher
{
    private readonly NotificationRetryOptions retrySettings = retryOptions.Value;

    /// <inheritdoc />
    public async Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken)
    {
        var scanUtc = timeProvider.GetUtcNow();
        var eligibleMessageIds = await database.NotificationOutboxes
            .AsNoTracking()
            .Where(message =>
                message.Status == "Pending" &&
                message.NextAttemptAtUtc <= scanUtc &&
                (message.LeaseToken == null || message.LeaseExpiresAtUtc <= scanUtc))
            .OrderBy(message => message.CreatedAtUtc)
            .ThenBy(message => message.Id)
            .Select(message => message.Id)
            .ToArrayAsync(cancellationToken);
        var failedWorkItemIds = new List<Guid>();
        var notificationAttemptCount = 0;

        foreach (var messageId in eligibleMessageIds)
        {
            var claimUtc = timeProvider.GetUtcNow();
            var leaseToken = Guid.NewGuid();
            var leaseExpiresAtUtc = dispatchPolicy.CalculateLeaseExpiration(claimUtc);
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
                continue;
            }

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

            notificationAttemptCount++;
            bool acknowledged;
            try
            {
                acknowledged = dispatchPolicy.SelectDeliveryRoute(message.NotificationKind) ==
                    NotificationDeliveryRoute.Escalation
                    ? await notificationSender.SendEscalationAsync(
                        ToNotification(workItem),
                        message.IdempotencyKey,
                        cancellationToken)
                    : await notificationSender.SendOverdueAsync(
                        ToNotification(workItem),
                        message.IdempotencyKey,
                        cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                acknowledged = false;
            }

            var completion = dispatchPolicy.DecideCompletion(
                acknowledged,
                retrySettings.EnableExhaustion,
                message.AttemptCount,
                retrySettings.MaximumAttempts);
            if (completion == NotificationDispatchCompletion.MarkSent)
            {
                await MarkSentAsync(
                    messageId,
                    leaseToken,
                    timeProvider.GetUtcNow(),
                    cancellationToken);
                continue;
            }

            failedWorkItemIds.Add(message.WorkItemId);
            if (completion == NotificationDispatchCompletion.MarkExhausted)
            {
                await MarkExhaustedAsync(
                    messageId,
                    leaseToken,
                    cancellationToken);
                continue;
            }

            var nextAttemptAtUtc = dispatchPolicy.CalculateNextAttemptAtUtc(
                message.NotificationKind,
                message.AttemptCount,
                timeProvider.GetUtcNow());
            await ScheduleRetryAsync(
                messageId,
                leaseToken,
                nextAttemptAtUtc,
                cancellationToken);
        }

        return new NotificationDispatchSummary(
            notificationAttemptCount,
            failedWorkItemIds.Count,
            failedWorkItemIds.ToArray());
    }

    private async Task MarkExhaustedAsync(
        Guid messageId,
        Guid leaseToken,
        CancellationToken cancellationToken)
    {
        await database.NotificationOutboxes
            .Where(message =>
                message.Id == messageId &&
                message.Status == "Pending" &&
                message.LeaseToken == leaseToken)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Status, "Exhausted")
                    .SetProperty(message => message.LeaseToken, (Guid?)null)
                    .SetProperty(message => message.LeaseExpiresAtUtc, (DateTimeOffset?)null),
                cancellationToken);
    }

    private static WorkItemNotification ToNotification(WorkItem workItem) =>
        new(
            workItem.Id,
            workItem.Title,
            workItem.Priority,
            workItem.DueAtUtc,
            workItem.Assignee);

    private async Task MarkSentAsync(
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

    private async Task ScheduleRetryAsync(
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
