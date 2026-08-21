using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day14SeventyTwoHourEscalationOracleTests
{
    [Fact]
    public async Task ProcessAsync_RoutesSeventyTwoHourBoundaryAndPreservesHighPriorityRule()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var utcNow = new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);
        using var factory = new WorkItemsApiFactory(utcNow);
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var normalAtBoundary = CreateWorkItem("一般優先序剛好逾期七十二小時", "Open", "Normal", utcNow.AddHours(-72));
        var normalBeforeBoundary = CreateWorkItem(
            "一般優先序尚未滿七十二小時",
            "Open",
            "Normal",
            utcNow.AddHours(-72).AddMilliseconds(1));
        var highAtBoundary = CreateWorkItem("高優先序剛好逾期二十四小時", "Open", "High", utcNow.AddHours(-24));
        database.WorkItems.AddRange(normalAtBoundary, normalBeforeBoundary, highAtBoundary);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(utcNow));

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(3, summary.ProcessedCount);
        Assert.Equal(3, summary.NotificationAttemptCount);
        Assert.Equal(
            new[] { normalAtBoundary.Id, highAtBoundary.Id }.Order().ToArray(),
            notificationGateway.EscalationWorkItemIds.Order().ToArray());
        Assert.Equal([normalBeforeBoundary.Id], notificationGateway.OverdueWorkItemIds);
    }

    [Fact]
    public async Task ProcessAsync_WhenSeventyTwoHourItemIsAlreadyOverdue_RepeatsEscalation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = CreateWorkItem(
            "一般優先序七十二小時重跑",
            "Overdue",
            "Normal",
            factory.UtcNow.AddHours(-73));
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(factory.UtcNow));

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(0, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([workItem.Id], notificationGateway.EscalationWorkItemIds);
    }

    [Fact]
    public async Task ProcessAsync_WhenSeventyTwoHourEscalationFails_PreservesFailureAndStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var failedWorkItemId = Guid.NewGuid();
        var notificationGateway = new OracleNotificationGateway(failedWorkItemId);
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = CreateWorkItem(
            "一般優先序七十二小時通知失敗",
            "Open",
            "Normal",
            factory.UtcNow.AddHours(-73),
            failedWorkItemId);
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(factory.UtcNow));

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal([workItem.Id], summary.FailedNotificationWorkItemIds);
        database.ChangeTracker.Clear();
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
        Guid? id = null)
    {
        var workItem = new WorkItem
        {
            Id = id ?? Guid.NewGuid(),
            Title = title,
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };

        if (status == "Overdue")
        {
            workItem.MarkOverdue();
        }

        return workItem;
    }

    private sealed class OracleNotificationGateway(Guid? failedWorkItemId = null)
        : INotificationGateway
    {
        public List<Guid> OverdueWorkItemIds { get; } = [];

        public List<Guid> EscalationWorkItemIds { get; } = [];

        public Task<bool> SendOverdueAsync(
            WorkItem workItem,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OverdueWorkItemIds.Add(workItem.Id);
            return Task.FromResult(workItem.Id != failedWorkItemId);
        }

        public Task<bool> SendEscalationAsync(
            WorkItem workItem,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            EscalationWorkItemIds.Add(workItem.Id);
            return Task.FromResult(workItem.Id != failedWorkItemId);
        }
    }
}
