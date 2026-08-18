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
        var currentUtc = GetCurrentUtc();
        var dueIncompleteWorkItems = await FindDueIncompleteWorkItemsAsync(currentUtc, cancellationToken);
        var overdueProcessingSummary = await ProcessDueIncompleteWorkItemsAsync(
            dueIncompleteWorkItems,
            cancellationToken);

        await SaveOverdueStatusesAsync(cancellationToken);

        return CreateProcessOverdueResponse(overdueProcessingSummary);
    }

    private DateTimeOffset GetCurrentUtc() => timeProvider.GetUtcNow();

    private async Task<List<WorkItem>> FindDueIncompleteWorkItemsAsync(
        DateTimeOffset currentUtc,
        CancellationToken cancellationToken)
    {
        // 不可排除已是 Overdue 的項目；重複執行仍須再次嘗試通知。
        return await database.WorkItems
            .Where(workItem => workItem.Status != "Completed" && workItem.DueAtUtc <= currentUtc)
            .ToListAsync(cancellationToken);
    }

    private async Task<(int StatusChangeCount, int NotificationAttemptCount, int NotificationFailureCount)>
        ProcessDueIncompleteWorkItemsAsync(
            List<WorkItem> dueIncompleteWorkItems,
            CancellationToken cancellationToken)
    {
        var overdueStatusChangeCount = 0;
        var notificationAttemptCount = 0;
        var notificationFailureCount = 0;

        foreach (var workItem in dueIncompleteWorkItems)
        {
            var overdueProcessingResult = await ProcessDueIncompleteWorkItemAsync(workItem, cancellationToken);

            overdueStatusChangeCount = CountOverdueStatusChange(
                overdueStatusChangeCount,
                overdueProcessingResult.StatusChangedToOverdue);
            notificationAttemptCount = CountNotificationAttempt(notificationAttemptCount);
            notificationFailureCount = CountNotificationFailure(
                notificationFailureCount,
                overdueProcessingResult.NotificationSucceeded);
        }

        return (overdueStatusChangeCount, notificationAttemptCount, notificationFailureCount);
    }

    private async Task SaveOverdueStatusesAsync(CancellationToken cancellationToken)
    {
        // 通知必須先於狀態儲存；即使通知回報失敗，仍須儲存 Overdue 狀態。
        await database.SaveChangesAsync(cancellationToken);
    }

    private ActionResult<ProcessOverdueResponse> CreateProcessOverdueResponse(
        (int StatusChangeCount, int NotificationAttemptCount, int NotificationFailureCount) overdueProcessingSummary) =>
        Ok(new ProcessOverdueResponse(
            overdueProcessingSummary.StatusChangeCount,
            overdueProcessingSummary.NotificationAttemptCount,
            overdueProcessingSummary.NotificationFailureCount));

    private async Task<(bool StatusChangedToOverdue, bool NotificationSucceeded)> ProcessDueIncompleteWorkItemAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        var statusChangedToOverdue = ApplyOverdueStatus(workItem);
        var notificationSucceeded = await AttemptOverdueNotificationAsync(workItem, cancellationToken);

        return (statusChangedToOverdue, notificationSucceeded);
    }

    private static bool ApplyOverdueStatus(WorkItem workItem)
    {
        var statusChangedToOverdue = workItem.Status != "Overdue";

        if (statusChangedToOverdue)
        {
            workItem.Status = "Overdue";
        }

        return statusChangedToOverdue;
    }

    private async Task<bool> AttemptOverdueNotificationAsync(
        WorkItem workItem,
        CancellationToken cancellationToken) =>
        await notificationGateway.SendOverdueAsync(
            workItem,
            cancellationToken);

    private static int CountOverdueStatusChange(int currentCount, bool statusChangedToOverdue) =>
        statusChangedToOverdue ? currentCount + 1 : currentCount;

    private static int CountNotificationAttempt(int currentCount) => currentCount + 1;

    private static int CountNotificationFailure(int currentCount, bool notificationSucceeded) =>
        notificationSucceeded ? currentCount : currentCount + 1;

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
