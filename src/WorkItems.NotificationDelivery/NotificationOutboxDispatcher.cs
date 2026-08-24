namespace WorkItems.NotificationDelivery;

/// <summary>
/// 依序取得 Outbox Lease、傳送通知，並依 ACK 結果完成或安排重試。
/// </summary>
public sealed class NotificationOutboxDispatcher(
    INotificationOutboxStore store,
    IWorkItemNotificationSender notificationSender,
    TimeProvider timeProvider,
    NotificationDispatchPolicy dispatchPolicy) : INotificationOutboxDispatcher
{
    /// <inheritdoc />
    public async Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken)
    {
        var scanUtc = timeProvider.GetUtcNow();
        var eligibleMessageIds = await store.FindEligibleMessageIdsAsync(
            scanUtc,
            cancellationToken);
        var failedWorkItemIds = new List<Guid>();
        var notificationAttemptCount = 0;

        foreach (var messageId in eligibleMessageIds)
        {
            var claimUtc = timeProvider.GetUtcNow();
            var leaseToken = Guid.NewGuid();
            var leaseExpiresAtUtc = dispatchPolicy.CalculateLeaseExpiration(claimUtc);
            var claimed = await store.TryClaimAsync(
                messageId,
                leaseToken,
                claimUtc,
                leaseExpiresAtUtc,
                cancellationToken);

            if (!claimed)
            {
                continue;
            }

            var notification = await store.GetClaimedNotificationAsync(
                messageId,
                leaseToken,
                cancellationToken);

            notificationAttemptCount++;
            bool acknowledged;
            try
            {
                acknowledged = dispatchPolicy.SelectDeliveryRoute(
                    notification.NotificationKind) == NotificationDeliveryRoute.Escalation
                    ? await notificationSender.SendEscalationAsync(
                        notification.WorkItem,
                        notification.IdempotencyKey,
                        cancellationToken)
                    : await notificationSender.SendOverdueAsync(
                        notification.WorkItem,
                        notification.IdempotencyKey,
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

            if (dispatchPolicy.DecideCompletion(acknowledged) ==
                NotificationDispatchCompletion.MarkSent)
            {
                await store.MarkSentAsync(
                    messageId,
                    leaseToken,
                    timeProvider.GetUtcNow(),
                    cancellationToken);
                continue;
            }

            failedWorkItemIds.Add(notification.WorkItemId);
            var nextAttemptAtUtc = dispatchPolicy.CalculateNextAttemptAtUtc(
                notification.NotificationKind,
                notification.AttemptCount,
                timeProvider.GetUtcNow());
            await store.ScheduleRetryAsync(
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
}
