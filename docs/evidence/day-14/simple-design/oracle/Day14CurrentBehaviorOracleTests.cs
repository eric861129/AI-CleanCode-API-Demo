using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day14CurrentBehaviorOracleTests
{
    [Fact]
    public async Task ProcessAsync_RoutesCurrentEscalationRuleWithoutBehaviorDrift()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var utcNow = new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);
        using var factory = new WorkItemsApiFactory(utcNow);
        var notificationGateway = new OracleNotificationGateway();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var highAtBoundary = CreateWorkItem("高優先序剛好逾期二十四小時", "High", utcNow.AddHours(-24));
        var highBeforeBoundary = CreateWorkItem(
            "高優先序尚未滿二十四小時",
            "High",
            utcNow.AddHours(-24).AddMilliseconds(1));
        var normalPastBoundary = CreateWorkItem("一般優先序超過二十四小時", "Normal", utcNow.AddHours(-48));
        database.WorkItems.AddRange(highAtBoundary, highBeforeBoundary, normalPastBoundary);
        await database.SaveChangesAsync(cancellationToken);
        var processor = new OverdueWorkItemProcessor(
            database,
            notificationGateway,
            new FixedTimeProvider(utcNow));

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(3, summary.ProcessedCount);
        Assert.Equal(3, summary.NotificationAttemptCount);
        Assert.Equal([highAtBoundary.Id], notificationGateway.EscalationWorkItemIds);
        Assert.Equal(
            new[] { highBeforeBoundary.Id, normalPastBoundary.Id }.Order().ToArray(),
            notificationGateway.OverdueWorkItemIds.Order().ToArray());
    }

    private static WorkItem CreateWorkItem(
        string title,
        string priority,
        DateTimeOffset dueAtUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };

    private sealed class OracleNotificationGateway : INotificationGateway
    {
        public List<Guid> OverdueWorkItemIds { get; } = [];

        public List<Guid> EscalationWorkItemIds { get; } = [];

        public Task<bool> SendOverdueAsync(
            WorkItem workItem,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            OverdueWorkItemIds.Add(workItem.Id);
            return Task.FromResult(true);
        }

        public Task<bool> SendEscalationAsync(
            WorkItem workItem,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            EscalationWorkItemIds.Add(workItem.Id);
            return Task.FromResult(true);
        }
    }
}
