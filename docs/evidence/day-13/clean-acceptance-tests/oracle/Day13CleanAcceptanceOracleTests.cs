using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day13CleanAcceptanceOracleTests
{
    [Fact]
    public async Task ProcessAsync_RoutesOnlyDelayedHighPriorityItemsToEscalation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var utcNow = new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);
        using var factory = new WorkItemsApiFactory(utcNow);
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var highAtBoundary = CreateWorkItem(
            "高優先序剛好逾期二十四小時",
            "Open",
            "High",
            factory.UtcNow.AddHours(-24));
        var highBeforeBoundary = CreateWorkItem(
            "高優先序尚未滿二十四小時",
            "Open",
            "High",
            factory.UtcNow.AddHours(-24).AddMilliseconds(1));
        var normalPastBoundary = CreateWorkItem(
            "一般優先序已超過二十四小時",
            "Open",
            "Normal",
            factory.UtcNow.AddHours(-48));
        database.WorkItems.AddRange(highAtBoundary, highBeforeBoundary, normalPastBoundary);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(factory.UtcNow));

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(3, summary.ProcessedCount);
        Assert.Equal(3, summary.NotificationAttemptCount);
        Assert.Equal(0, summary.NotificationFailureCount);
        Assert.Equal([highAtBoundary.Id], notificationGateway.EscalationWorkItemIds);
        Assert.Equal(
            new[] { highBeforeBoundary.Id, normalPastBoundary.Id }.Order().ToArray(),
            notificationGateway.OverdueWorkItemIds.Order().ToArray());
    }

    [Fact]
    public async Task ProcessAsync_WhenEscalationFails_PreservesSummaryAndStatusBehavior()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var failedWorkItemId = Guid.NewGuid();
        var notificationGateway = new OracleNotificationGateway(failedWorkItemId);
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = CreateWorkItem(
            "升級通知失敗",
            "Open",
            "High",
            factory.UtcNow.AddHours(-25),
            failedWorkItemId);
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(factory.UtcNow));

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal([workItem.Id], summary.FailedNotificationWorkItemIds);
        database.ChangeTracker.Clear();
        var persistedStatus = await database.WorkItems
            .AsNoTracking()
            .Where(candidate => candidate.Id == workItem.Id)
            .Select(candidate => candidate.Status)
            .SingleAsync(cancellationToken);
        Assert.Equal("Overdue", persistedStatus);
    }

    [Fact]
    public async Task ProcessAsync_WhenHighPriorityItemIsAlreadyOverdue_RepeatsEscalation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = CreateWorkItem(
            "重跑升級通知",
            "Overdue",
            "High",
            factory.UtcNow.AddHours(-30));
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
        Assert.Empty(notificationGateway.OverdueWorkItemIds);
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
