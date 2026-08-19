using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;

namespace WorkItems.Api;

/// <summary>
/// 提供工作項目的建立、指派、完成與逾期處理 API。
/// </summary>
[ApiController]
[Route("api/work-items")]
public sealed class WorkItemsController(
    WorkItemsDbContext database,
    INotificationGateway notificationGateway,
    TimeProvider timeProvider) : ControllerBase
{
    /// <summary>
    /// 建立工作項目。
    /// </summary>
    /// <param name="request">建立工作項目的輸入資料。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>建立後的工作項目。</returns>
    [HttpPost]
    [ProducesResponseType<WorkItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkItemResponse>> Create(
        CreateWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors[nameof(request.Title)] = ["標題為必填欄位。"];
        }
        else if (request.Title.Length > 200)
        {
            errors[nameof(request.Title)] = ["標題不可超過 200 個字元。"];
        }

        if (request.Priority != "Normal" && request.Priority != "High")
        {
            errors[nameof(request.Priority)] = ["優先序只接受 Normal 或 High。"];
        }

        if (request.DueAtUtc == default)
        {
            errors[nameof(request.DueAtUtc)] = ["到期時間為必填欄位。"];
        }

        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        var item = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Priority = request.Priority,
            Status = "Open",
            DueAtUtc = request.DueAtUtc,
            Assignee = null,
            CreatedAtUtc = timeProvider.GetUtcNow()
        };

        database.WorkItems.Add(item);
        await database.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ToResponse(item));
    }

    /// <summary>
    /// 指派工作項目負責人。
    /// </summary>
    /// <param name="id">工作項目識別碼。</param>
    /// <param name="request">負責人輸入資料。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>更新後的工作項目；找不到資料時回傳 404。</returns>
    [HttpPut("{id:guid}/assignee")]
    [ProducesResponseType<WorkItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkItemResponse>> Assign(
        Guid id,
        AssignWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Assignee) || request.Assignee.Length > 200)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    [nameof(request.Assignee)] = ["負責人為必填欄位，且不可超過 200 個字元。"]
                }));
        }

        var item = await database.WorkItems.FirstOrDefaultAsync(
            workItem => workItem.Id == id,
            cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        item.Assignee = request.Assignee.Trim();
        await database.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(item));
    }

    /// <summary>
    /// 將工作項目標記為完成。
    /// </summary>
    /// <param name="id">工作項目識別碼。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>完成後的工作項目；找不到資料時回傳 404。</returns>
    [HttpPut("{id:guid}/complete")]
    [ProducesResponseType<WorkItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkItemResponse>> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var item = await database.WorkItems.FirstOrDefaultAsync(
            workItem => workItem.Id == id,
            cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        item.Status = "Completed";
        await database.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(item));
    }

    /// <summary>
    /// 處理目前已到期且尚未完成的工作項目。
    /// </summary>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>本次狀態轉換與通知嘗試摘要。</returns>
    [HttpPost("process-overdue")]
    [ProducesResponseType<ProcessOverdueResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProcessOverdueResponse>> ProcessOverdue(
        CancellationToken cancellationToken)
    {
        var dueIncompleteWorkItems = await FindDueIncompleteWorkItemsAsync(cancellationToken);
        var processor = new OverdueBatchProcessor(
            dueIncompleteWorkItems,
            notificationGateway,
            cancellationToken);
        var processingSummary = await processor.ProcessDueIncompleteWorkItemsAsync();

        // 通知必須先於狀態儲存；即使通知回報失敗，仍須儲存 Overdue 狀態。
        await database.SaveChangesAsync(cancellationToken);

        return Ok(processingSummary);
    }

    private async Task<List<WorkItem>> FindDueIncompleteWorkItemsAsync(
        CancellationToken cancellationToken)
    {
        var currentUtc = timeProvider.GetUtcNow();

        // 不可排除已是 Overdue 的項目；重複執行仍須再次嘗試通知。
        return await database.WorkItems
            .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= currentUtc)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// 封裝單次逾期批次的處理依賴與摘要計算，不跨 Request 共用狀態。
    /// </summary>
    private sealed class OverdueBatchProcessor(
        IReadOnlyCollection<WorkItem> dueIncompleteWorkItems,
        INotificationGateway notificationGateway,
        CancellationToken cancellationToken)
    {
        public async Task<ProcessOverdueResponse> ProcessDueIncompleteWorkItemsAsync()
        {
            var summary = new OverdueProcessingSummary(0, 0, 0, []);

            foreach (var workItem in dueIncompleteWorkItems)
            {
                var result = await ApplyOverdueStatusAndAttemptNotificationAsync(workItem);
                summary = summary.Record(result);
            }

            return summary.ToResponse();
        }

        private async Task<OverdueProcessingResult> ApplyOverdueStatusAndAttemptNotificationAsync(
            WorkItem workItem)
        {
            var statusChangedToOverdue = workItem.Status != "Overdue";

            if (statusChangedToOverdue)
            {
                workItem.Status = "Overdue";
            }

            var notificationSucceeded = await notificationGateway.SendOverdueAsync(
                workItem,
                cancellationToken);

            return new OverdueProcessingResult(
                workItem.Id,
                statusChangedToOverdue,
                notificationSucceeded);
        }
    }

    /// <summary>
    /// 集中保存逾期批次三項摘要的更新規則。
    /// </summary>
    private readonly record struct OverdueProcessingSummary(
        int OverdueStatusChangeCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds)
    {
        public OverdueProcessingSummary Record(OverdueProcessingResult result) =>
            new(
                OverdueStatusChangeCount + (result.StatusChangedToOverdue ? 1 : 0),
                NotificationAttemptCount + 1,
                NotificationFailureCount + (result.NotificationSucceeded ? 0 : 1),
                result.NotificationSucceeded
                    ? FailedNotificationWorkItemIds
                    : [.. FailedNotificationWorkItemIds, result.WorkItemId]);

        public ProcessOverdueResponse ToResponse() =>
            new(
                OverdueStatusChangeCount,
                NotificationAttemptCount,
                NotificationFailureCount,
                FailedNotificationWorkItemIds);
    }

    private readonly record struct OverdueProcessingResult(
        Guid WorkItemId,
        bool StatusChangedToOverdue,
        bool NotificationSucceeded);

    private static WorkItemResponse ToResponse(WorkItem item) =>
        new(
            item.Id,
            item.Title,
            item.Priority,
            item.Status,
            item.DueAtUtc,
            item.Assignee,
            item.CreatedAtUtc);
}
