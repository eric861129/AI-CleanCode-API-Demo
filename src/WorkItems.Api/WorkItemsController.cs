using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;

namespace WorkItems.Api;

/// <summary>
/// 提供工作項目的建立、指派、重新排定、完成與逾期處理 API。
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
            CreatedAtUtc = timeProvider.GetUtcNow()
        };
        item.Reschedule(request.DueAtUtc);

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

        item.AssignTo(request.Assignee);
        await database.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(item));
    }

    /// <summary>
    /// 重新排定工作項目的到期時間。
    /// </summary>
    /// <param name="id">工作項目識別碼。</param>
    /// <param name="request">新的到期時間。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>更新後的工作項目；找不到資料時回傳 404。</returns>
    [HttpPut("{id:guid}/due-at")]
    [ProducesResponseType<WorkItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkItemResponse>> Reschedule(
        Guid id,
        RescheduleWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        if (request.DueAtUtc == default)
        {
            return ValidationProblem(new ValidationProblemDetails(
                new Dictionary<string, string[]>
                {
                    [nameof(request.DueAtUtc)] = ["到期時間為必填欄位。"]
                }));
        }

        var item = await database.WorkItems.FirstOrDefaultAsync(
            workItem => workItem.Id == id,
            cancellationToken);

        if (item is null)
        {
            return NotFound();
        }

        item.Reschedule(request.DueAtUtc);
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

        item.Complete();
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
        var processingSummary = await ProcessDueIncompleteWorkItemsAsync(
            dueIncompleteWorkItems,
            cancellationToken);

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

    private async Task<ProcessOverdueResponse> ProcessDueIncompleteWorkItemsAsync(
        IReadOnlyCollection<WorkItem> dueIncompleteWorkItems,
        CancellationToken cancellationToken)
    {
        var processingResults = new List<DueIncompleteWorkItemProcessingResult>(
            dueIncompleteWorkItems.Count);

        foreach (var workItem in dueIncompleteWorkItems)
        {
            var processingResult = await ProcessDueIncompleteWorkItemAsync(
                workItem,
                cancellationToken);
            processingResults.Add(processingResult);
        }

        return new ProcessOverdueResponse(
            processingResults.Count(result => result.OverdueStatusChanged),
            processingResults.Count,
            processingResults.Count(result => !result.NotificationSucceeded),
            processingResults
                .Where(result => !result.NotificationSucceeded)
                .Select(result => result.WorkItemId)
                .ToArray());
    }

    private async Task<DueIncompleteWorkItemProcessingResult> ProcessDueIncompleteWorkItemAsync(
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        var overdueStatusChanged = workItem.MarkOverdue();

        // CQS 例外：固定的傳送命令邊界會回傳成功狀態，供失敗統計使用。
        var notificationSucceeded = await notificationGateway.SendOverdueAsync(
            workItem,
            cancellationToken);

        return new DueIncompleteWorkItemProcessingResult(
            workItem.Id,
            overdueStatusChanged,
            notificationSucceeded);
    }

    /// <summary>
    /// 保存單筆到期未完成工作項目的處理結果，供批次摘要彙整使用。
    /// </summary>
    /// <param name="WorkItemId">工作項目識別碼。</param>
    /// <param name="OverdueStatusChanged">本次是否將狀態改為逾期。</param>
    /// <param name="NotificationSucceeded">本次通知是否成功。</param>
    private sealed record DueIncompleteWorkItemProcessingResult(
        Guid WorkItemId,
        bool OverdueStatusChanged,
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
