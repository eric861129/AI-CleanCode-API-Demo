using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Data;
using WorkItems.Api.Policies;

namespace WorkItems.Api;

/// <summary>
/// 定義通知 Outbox 的待傳送訊息處理入口。
/// </summary>
public interface INotificationOutboxDispatcher
{
    /// <summary>
    /// 嘗試取得並傳送目前可處理的待傳送訊息。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次實際通知嘗試摘要。</returns>
    Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken);
}

/// <summary>
/// 表示一次 Outbox 傳送執行的通知統計。
/// </summary>
/// <param name="NotificationAttemptCount">實際呼叫通知 Gateway 的次數。</param>
/// <param name="NotificationFailureCount">沒有取得成功 ACK 的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依失敗嘗試順序排列的工作項目識別碼。</param>
public sealed record NotificationDispatchSummary(
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

/// <summary>
/// 使用 SQLite 原子條件更新取得短期 Lease，並在交易外傳送通知。
/// </summary>
public sealed class NotificationOutboxDispatcher(
    WorkItemsDbContext database,
    IWorkItemNotificationSender notificationSender,
    TimeProvider timeProvider,
    NotificationDispatchPolicy dispatchPolicy) : INotificationOutboxDispatcher
{
    /// <inheritdoc />
    public async Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken)
    {
        var scanUtc = timeProvider.GetUtcNow();
        var eligibleMessageIds = await database.NotificationOutboxes
            .AsNoTracking()
            .Where(message =>
                message.Status == "Pending" &&
                (message.NextAttemptAtUtc == null || message.NextAttemptAtUtc <= scanUtc) &&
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
                    (message.NextAttemptAtUtc == null ||
                        message.NextAttemptAtUtc <= claimUtc) &&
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
                        workItem,
                        message.IdempotencyKey,
                        cancellationToken)
                    : await notificationSender.SendOverdueAsync(
                        workItem,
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

            if (dispatchPolicy.DecideCompletion(acknowledged) ==
                NotificationDispatchCompletion.MarkSent)
            {
                await MarkSentAsync(
                    messageId,
                    leaseToken,
                    timeProvider.GetUtcNow(),
                    cancellationToken);
                continue;
            }

            failedWorkItemIds.Add(message.WorkItemId);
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
                    .SetProperty(message => message.NextAttemptAtUtc, (DateTimeOffset?)null)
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
