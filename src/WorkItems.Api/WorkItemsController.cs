using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Api.UseCases.OverdueProcessing;

namespace WorkItems.Api;

/// <summary>
/// 提供工作項目的建立、指派、完成與逾期處理 API。
/// </summary>
[ApiController]
[Route("api/work-items")]
public sealed class WorkItemsController(
    WorkItemsDbContext database,
    TimeProvider timeProvider,
    IOverdueWorkItemProcessor overdueWorkItemProcessor) : ControllerBase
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
            DueAtUtc = request.DueAtUtc,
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

        item.AssignTo(request.Assignee);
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
        var processingSummary = await overdueWorkItemProcessor.ProcessAsync(cancellationToken);

        return Ok(new ProcessOverdueResponse(
            processingSummary.ProcessedCount,
            processingSummary.NotificationAttemptCount,
            processingSummary.NotificationFailureCount,
            processingSummary.FailedNotificationWorkItemIds));
    }

    /// <summary>
    /// 人工重新排定工作項目的既有逾期通知。
    /// </summary>
    /// <param name="id">工作項目識別碼。</param>
    /// <param name="retryScheduler">人工重新排定逾期通知的應用程式能力。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>既有通知意圖已重新排定為可立即處理時回傳 202。</returns>
    [HttpPost("{id:guid}/overdue-notification/retry")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RetryOverdueNotification(
        Guid id,
        [FromServices] IOverdueNotificationRetryScheduler retryScheduler,
        CancellationToken cancellationToken)
    {
        var result = await retryScheduler.ScheduleAsync(id, cancellationToken);

        if (result == OverdueNotificationRetryScheduleResult.WorkItemNotFound)
        {
            return NotFound();
        }

        return result switch
        {
            OverdueNotificationRetryScheduleResult.Accepted => Accepted(),
            OverdueNotificationRetryScheduleResult.WorkItemNotOverdue => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "工作項目狀態不允許重送逾期通知。",
                detail: "只有 Overdue 狀態的工作項目可以重送逾期通知。"),
            OverdueNotificationRetryScheduleResult.NoPendingNotification => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "找不到可重試的逾期通知。",
                detail: "工作項目目前沒有待傳送且可重新排定的逾期通知。"),
            _ => throw new InvalidOperationException($"未知的人工通知重試結果：{result}。")
        };
    }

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
