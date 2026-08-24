namespace WorkItems.NotificationDelivery;

/// <summary>
/// 取得通知 Lease、在交易外傳送通知，並依 ACK 更新 Outbox。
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
            var claimedNotification = await store.TryClaimAsync(
                messageId,
                leaseToken,
                claimUtc,
                dispatchPolicy.CalculateLeaseExpiration(claimUtc),
                cancellationToken);

            if (claimedNotification is null)
            {
                continue;
            }

            notificationAttemptCount++;
            bool acknowledged;
            try
            {
                acknowledged = dispatchPolicy.SelectDeliveryRoute(
                        claimedNotification.NotificationKind) ==
                    NotificationDeliveryRoute.Escalation
                    ? await notificationSender.SendEscalationAsync(
                        claimedNotification.WorkItem,
                        claimedNotification.IdempotencyKey,
                        cancellationToken)
                    : await notificationSender.SendOverdueAsync(
                        claimedNotification.WorkItem,
                        claimedNotification.IdempotencyKey,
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

            failedWorkItemIds.Add(claimedNotification.WorkItemId);
            var nextAttemptAtUtc = dispatchPolicy.CalculateNextAttemptAtUtc(
                claimedNotification.NotificationKind,
                claimedNotification.AttemptCount,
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
