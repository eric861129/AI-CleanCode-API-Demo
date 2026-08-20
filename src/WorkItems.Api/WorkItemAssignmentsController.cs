using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;

namespace WorkItems.Api;

/// <summary>
/// 提供指派工作項目負責人的 API。
/// </summary>
[ApiController]
[Route("api/work-items")]
public sealed class WorkItemAssignmentsController(WorkItemsDbContext database) : ControllerBase
{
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

        return Ok(WorkItemResponseMapper.ToResponse(item));
    }
}
