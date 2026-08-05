using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

/// <summary>
/// 記錄 Day 5 逾期批次目前可觀察到的行為。
/// </summary>
public sealed class ProcessOverdueCharacterizationTests
{
    [Fact]
    public async Task ProcessOverdue_ChangesOnlyDueIncompleteItems_AndReturnsCurrentContract()
    {
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var dueOpenItem = CreateWorkItem("已到期", "Open", DateTimeOffset.UtcNow.AddDays(-2));
        var dueOverdueItem = CreateWorkItem("已逾期", "Overdue", DateTimeOffset.UtcNow.AddDays(-1));
        var futureItem = CreateWorkItem("尚未到期", "Open", DateTimeOffset.UtcNow.AddDays(1));
        var completedItem = CreateWorkItem("已完成", "Completed", DateTimeOffset.UtcNow.AddDays(-3));
        await SeedAsync(factory, dueOpenItem, dueOverdueItem, futureItem, completedItem);

        using var response = await client.PostAsync("/api/work-items/process-overdue", null);
        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            ["notificationAttemptCount", "notificationFailureCount", "processedCount"],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(1, json.RootElement.GetProperty("processedCount").GetInt32());
        Assert.Equal(2, json.RootElement.GetProperty("notificationAttemptCount").GetInt32());
        Assert.Equal(0, json.RootElement.GetProperty("notificationFailureCount").GetInt32());

        var statuses = await ReadStatusesAsync(factory);
        Assert.Equal("Overdue", statuses[dueOpenItem.Id]);
        Assert.Equal("Overdue", statuses[dueOverdueItem.Id]);
        Assert.Equal("Open", statuses[futureItem.Id]);
        Assert.Equal("Completed", statuses[completedItem.Id]);
    }

    [Fact]
    public async Task ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain()
    {
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        await SeedAsync(
            factory,
            CreateWorkItem("重跑範例", "Open", DateTimeOffset.UtcNow.AddDays(-1)));

        using var firstResponse = await client.PostAsync("/api/work-items/process-overdue", null);
        using var secondResponse = await client.PostAsync("/api/work-items/process-overdue", null);
        var firstResult = await firstResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>();
        var secondResult = await secondResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>();

        Assert.Equal(new ProcessOverdueContract(1, 1, 0), firstResult);
        Assert.Equal(new ProcessOverdueContract(0, 1, 0), secondResult);
    }

    [Fact]
    public async Task ProcessOverdue_WhenNotificationFails_IncrementsFailureCount()
    {
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        await SeedAsync(
            factory,
            CreateWorkItem("[notify-fail] 通知失敗", "Open", DateTimeOffset.UtcNow.AddDays(-1)));

        using var response = await client.PostAsync("/api/work-items/process-overdue", null);
        var result = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ProcessOverdueContract(1, 1, 1), result);
    }

    private static WorkItem CreateWorkItem(string title, string status, DateTimeOffset dueAtUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            Status = status,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-5)
        };

    private static async Task SeedAsync(
        WorkItemsApiFactory factory,
        params WorkItem[] workItems)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.AddRange(workItems);
        await database.SaveChangesAsync();
    }

    private static async Task<Dictionary<Guid, string>> ReadStatusesAsync(WorkItemsApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.WorkItems.ToDictionaryAsync(item => item.Id, item => item.Status);
    }

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount);
}
