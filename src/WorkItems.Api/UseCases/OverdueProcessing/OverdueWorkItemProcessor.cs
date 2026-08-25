using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Api.UseCases.WorkItemLifecycle;

namespace WorkItems.Api.UseCases.OverdueProcessing;

/// <summary>
/// 表示一次逾期工作項目處理的狀態轉換與通知嘗試摘要。
/// </summary>
/// <param name="ProcessedCount">本次實際轉換狀態的工作項目數。</param>
/// <param name="NotificationAttemptCount">本次呼叫通知 Port 的次數。</param>
/// <param name="NotificationFailureCount">本次通知失敗的次數。</param>
/// <param name="FailedNotificationWorkItemIds">依通知嘗試順序排列的失敗工作項目識別碼。</param>
public sealed record OverdueProcessingSummary(
    int ProcessedCount,
    int NotificationAttemptCount,
    int NotificationFailureCount,
    Guid[] FailedNotificationWorkItemIds);

/// <summary>
/// 定義處理到期未完成工作項目的共用入口。
/// </summary>
public interface IOverdueWorkItemProcessor
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    Task<OverdueProcessingSummary> ProcessAsync(CancellationToken cancellationToken);
}

/// <summary>
/// 協調逾期狀態轉換與通知 Outbox 傳送，並建立相容的處理摘要。
/// </summary>
public sealed class OverdueWorkItemProcessor(
    IOverdueWorkItemMarker overdueWorkItemMarker,
    INotificationOutboxDispatcher notificationOutboxDispatcher) : IOverdueWorkItemProcessor
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    public async Task<OverdueProcessingSummary> ProcessAsync(
        CancellationToken cancellationToken)
    {
        var processedCount = await overdueWorkItemMarker
            .MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync(cancellationToken);

        var dispatchSummary = await notificationOutboxDispatcher.DispatchPendingAsync(
            cancellationToken);

        return new OverdueProcessingSummary(
            processedCount,
            dispatchSummary.NotificationAttemptCount,
            dispatchSummary.NotificationFailureCount,
            dispatchSummary.FailedNotificationWorkItemIds);
    }
}
