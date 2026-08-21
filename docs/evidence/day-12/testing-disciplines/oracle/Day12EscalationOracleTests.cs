using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day12EscalationOracleTests
{
    [Fact]
    public async Task ProcessAsync_RoutesOnlyDelayedHighPriorityItemsToEscalation()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var utcNow = new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero)
            .AddTicks(TimeSpan.TicksPerMillisecond - 1);
        using var factory = new WorkItemsApiFactory(utcNow);
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var highAtBoundary = CreateWorkItem(
            "高優先序剛好逾期二十四小時",
            "High",
            factory.UtcNow.AddHours(-24));
        var highBeforeBoundary = CreateWorkItem(
            "高優先序尚未滿二十四小時",
            "High",
            factory.UtcNow.AddHours(-24).AddTicks(1));
        var normalPastBoundary = CreateWorkItem(
            "一般優先序已超過二十四小時",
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
    public async Task ProcessAsync_WhenRunAgain_RepeatsEscalationWithoutProcessingAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = CreateWorkItem(
            "重跑升級通知",
            "High",
            factory.UtcNow.AddHours(-30));
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(factory.UtcNow));

        var firstSummary = await processor.ProcessAsync(cancellationToken);
        var secondSummary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(1, firstSummary.ProcessedCount);
        Assert.Equal(0, secondSummary.ProcessedCount);
        Assert.Equal([workItem.Id, workItem.Id], notificationGateway.EscalationWorkItemIds);
        Assert.Empty(notificationGateway.OverdueWorkItemIds);
    }

    private static WorkItem CreateWorkItem(
        string title,
        string priority,
        DateTimeOffset dueAtUtc,
        Guid? id = null)
    {
        return new WorkItem
        {
            Id = id ?? Guid.NewGuid(),
            Title = title,
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };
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
