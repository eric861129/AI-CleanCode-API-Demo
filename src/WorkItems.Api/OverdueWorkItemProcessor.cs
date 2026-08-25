using WorkItems.Api.Contracts;
using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Api.UseCases.WorkItemLifecycle;

namespace WorkItems.Api;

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
    Task<ProcessOverdueResponse> ProcessAsync(CancellationToken cancellationToken);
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
    public async Task<ProcessOverdueResponse> ProcessAsync(CancellationToken cancellationToken)
    {
        var processedCount = await overdueWorkItemMarker
            .MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync(cancellationToken);

        var dispatchSummary = await notificationOutboxDispatcher.DispatchPendingAsync(
            cancellationToken);

        return new ProcessOverdueResponse(
            processedCount,
            dispatchSummary.NotificationAttemptCount,
            dispatchSummary.NotificationFailureCount,
            dispatchSummary.FailedNotificationWorkItemIds);
    }
}
