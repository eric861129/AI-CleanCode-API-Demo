using WorkItems.Api.Contracts;
using WorkItems.NotificationDelivery;
using WorkItems.WorkItemLifecycle;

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
/// 依既有相容順序協調逾期生命週期與通知傳送兩個 Use Case。
/// </summary>
public sealed class OverdueWorkItemProcessor(
    IOverdueWorkItemLifecycle overdueWorkItemLifecycle,
    INotificationOutboxDispatcher notificationOutboxDispatcher)
    : IOverdueWorkItemProcessor
{
    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    public async Task<ProcessOverdueResponse> ProcessAsync(CancellationToken cancellationToken)
    {
        var lifecycleSummary = await overdueWorkItemLifecycle.ProcessAsync(cancellationToken);
        var dispatchSummary = await notificationOutboxDispatcher.DispatchPendingAsync(
            cancellationToken);

        return new ProcessOverdueResponse(
            lifecycleSummary.ProcessedCount,
            dispatchSummary.NotificationAttemptCount,
            dispatchSummary.NotificationFailureCount,
            dispatchSummary.FailedNotificationWorkItemIds);
    }
}
