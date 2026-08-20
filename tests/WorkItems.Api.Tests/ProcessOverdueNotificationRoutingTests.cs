using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Contracts;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ProcessOverdueNotificationRoutingTests
{
    [Fact]
    public async Task HighPriorityItemExactly24HoursOverdue_WhenProcessed_UsesEscalationNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueNotificationScenario.GivenWorkItemAsync(
            priority: "High",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(24),
            notificationResult: NotificationResult.Succeeds,
            cancellationToken);

        await scenario.WhenOverdueItemsAreProcessedAsync(cancellationToken);

        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task HighPriorityItemOneMillisecondBefore24Hours_WhenProcessed_UsesRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueNotificationScenario.GivenWorkItemAsync(
            priority: "High",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(24) - TimeSpan.FromMilliseconds(1),
            notificationResult: NotificationResult.Succeeds,
            cancellationToken);

        await scenario.WhenOverdueItemsAreProcessedAsync(cancellationToken);

        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task NormalPriorityItemMoreThan24HoursOverdue_WhenProcessed_UsesRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueNotificationScenario.GivenWorkItemAsync(
            priority: "Normal",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(25),
            notificationResult: NotificationResult.Succeeds,
            cancellationToken);

        await scenario.WhenOverdueItemsAreProcessedAsync(cancellationToken);

        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task AlreadyOverdueHighPriorityItem_WhenProcessedAgain_RetriesEscalationWithoutIncreasingProcessedCount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueNotificationScenario.GivenWorkItemAsync(
            priority: "High",
            initialStatus: "Overdue",
            overdueBy: TimeSpan.FromHours(25),
            notificationResult: NotificationResult.Succeeds,
            cancellationToken);

        var summary = await scenario.WhenOverdueItemsAreProcessedAsync(cancellationToken);

        Assert.Equal(0, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task HighPriorityItem_WhenEscalationNotificationFails_ReportsFailureAndPersistsOverdueStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueNotificationScenario.GivenWorkItemAsync(
            priority: "High",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(25),
            notificationResult: NotificationResult.Fails,
            cancellationToken);

        var summary = await scenario.WhenOverdueItemsAreProcessedAsync(cancellationToken);

        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal([scenario.WorkItemId], summary.FailedNotificationWorkItemIds);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Equal("Overdue", await scenario.ReadPersistedStatusAsync(cancellationToken));
    }

    private enum NotificationResult
    {
        Succeeds,
        Fails
    }

    private sealed class OverdueNotificationScenario : IDisposable
    {
        private readonly WorkItemsApiFactory factory;

        private OverdueNotificationScenario(
            WorkItemsApiFactory factory,
            Guid workItemId)
        {
            this.factory = factory;
            WorkItemId = workItemId;
        }

        public Guid WorkItemId { get; }

        public IReadOnlyList<Guid> RegularOverdueNotificationWorkItemIds =>
            factory.Notifications.OverdueWorkItemIds;

        public IReadOnlyList<Guid> EscalationNotificationWorkItemIds =>
            factory.Notifications.EscalatedWorkItemIds;

        public static async Task<OverdueNotificationScenario> GivenWorkItemAsync(
            string priority,
            string initialStatus,
            TimeSpan overdueBy,
            NotificationResult notificationResult,
            CancellationToken cancellationToken)
        {
            var factory = new WorkItemsApiFactory(
                notificationHandler: (_, _) =>
                    Task.FromResult(notificationResult == NotificationResult.Succeeds));
            var workItem = new WorkItem
            {
                Id = Guid.NewGuid(),
                Title = "驗證逾期通知路由",
                Priority = priority,
                DueAtUtc = factory.UtcNow.Subtract(overdueBy),
                CreatedAtUtc = factory.UtcNow.AddDays(-2)
            };

            SetInitialStatus(workItem, initialStatus);

            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
            database.WorkItems.Add(workItem);
            await database.SaveChangesAsync(cancellationToken);

            return new OverdueNotificationScenario(factory, workItem.Id);
        }

        public async Task<ProcessOverdueResponse> WhenOverdueItemsAreProcessedAsync(
            CancellationToken cancellationToken)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var processor = scope.ServiceProvider.GetRequiredService<OverdueWorkItemProcessor>();
            return await processor.ProcessAsync(cancellationToken);
        }

        public async Task<string> ReadPersistedStatusAsync(CancellationToken cancellationToken)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
            return await database.WorkItems
                .AsNoTracking()
                .Where(workItem => workItem.Id == WorkItemId)
                .Select(workItem => workItem.Status)
                .SingleAsync(cancellationToken);
        }

        public void Dispose() => factory.Dispose();

        private static void SetInitialStatus(WorkItem workItem, string initialStatus)
        {
            switch (initialStatus)
            {
                case "Open":
                    break;
                case "Overdue":
                    workItem.MarkOverdue();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(initialStatus),
                        initialStatus,
                        "通知路由情境只接受 Open 或 Overdue 初始狀態。");
            }
        }
    }
}
