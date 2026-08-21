using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day15HostUnassignedEscalationOracleTests
{
    [Fact]
    public async Task ProcessOverdue_RoutesUnassignedItemsAndPreservesServiceLevelPolicies()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var unassignedAtDue = CreateWorkItem(
            "未指派且剛好到期",
            "Open",
            "Normal",
            factory.UtcNow);
        var assignedAtDue = CreateWorkItem(
            "已指派且剛好到期",
            "Open",
            "Normal",
            factory.UtcNow,
            assignee: "王小明");
        var assignedHighAtBoundary = CreateWorkItem(
            "已指派高優先序二十四小時",
            "Open",
            "High",
            factory.UtcNow.AddHours(-24),
            assignee: "王小明");
        var assignedNormalAtBoundary = CreateWorkItem(
            "已指派一般優先序七十二小時",
            "Open",
            "Normal",
            factory.UtcNow.AddHours(-72),
            assignee: "王小明");
        await SeedAsync(
            factory,
            cancellationToken,
            unassignedAtDue,
            assignedAtDue,
            assignedHighAtBoundary,
            assignedNormalAtBoundary);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueResponse>(
            cancellationToken: cancellationToken);

        Assert.NotNull(summary);
        Assert.Equal(4, summary.ProcessedCount);
        Assert.Equal(4, summary.NotificationAttemptCount);
        Assert.Equal(
            new[]
            {
                unassignedAtDue.Id,
                assignedHighAtBoundary.Id,
                assignedNormalAtBoundary.Id
            }.Order().ToArray(),
            factory.Notifications.EscalatedWorkItemIds.Order().ToArray());
        Assert.Equal([assignedAtDue.Id], factory.Notifications.OverdueWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_WhenUnassignedItemIsAlreadyOverdue_RepeatsEscalation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "未指派項目重跑",
            "Overdue",
            "Normal",
            factory.UtcNow.AddMinutes(-1));
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueResponse>(
            cancellationToken: cancellationToken);

        Assert.NotNull(summary);
        Assert.Equal(0, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([workItem.Id], factory.Notifications.EscalatedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_WhenUnassignedEscalationFails_PersistsStatusAndReportsFailure()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) => Task.FromResult(false));
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "未指派升級通知失敗",
            "Open",
            "Normal",
            factory.UtcNow.AddMinutes(-1));
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueResponse>(
            cancellationToken: cancellationToken);

        Assert.NotNull(summary);
        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal([workItem.Id], summary.FailedNotificationWorkItemIds);
        Assert.Equal([workItem.Id], factory.Notifications.EscalatedWorkItemIds);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        Assert.Equal(
            "Overdue",
            await database.WorkItems
                .AsNoTracking()
                .Where(candidate => candidate.Id == workItem.Id)
                .Select(candidate => candidate.Status)
                .SingleAsync(cancellationToken));
    }

    private static WorkItem CreateWorkItem(
        string title,
        string status,
        string priority,
        DateTimeOffset dueAtUtc,
        string? assignee = null)
    {
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };

        if (assignee is not null)
        {
            workItem.AssignTo(assignee);
        }

        if (status == "Overdue")
        {
            workItem.MarkOverdue();
        }

        return workItem;
    }

    private static async Task SeedAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken,
        params WorkItem[] workItems)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.AddRange(workItems);
        await database.SaveChangesAsync(cancellationToken);
    }
}
