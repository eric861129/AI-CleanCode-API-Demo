using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class OverdueNotificationRoutingTests
{
    [Fact]
    public async Task ProcessOverdue_HighPriorityItemOverdueForExactly24Hours_SendsEscalationNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueProcessingScenario.CreateAsync(
            priority: "High",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(24),
            notificationSucceeds: true,
            cancellationToken);

        var result = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(1, result.Summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_HighPriorityItemOneMillisecondBefore24HourBoundary_SendsRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueProcessingScenario.CreateAsync(
            priority: "High",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(24) - TimeSpan.FromMilliseconds(1),
            notificationSucceeds: true,
            cancellationToken);

        var result = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(1, result.Summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_NormalPriorityItemOverdueLongerThan24Hours_SendsRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueProcessingScenario.CreateAsync(
            priority: "Normal",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(48),
            notificationSucceeds: true,
            cancellationToken);

        var result = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(1, result.Summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_PreviouslyOverdueHighPriorityItemIsProcessedAgain_RetriesEscalationWithoutIncreasingProcessedCount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueProcessingScenario.CreateAsync(
            priority: "High",
            initialStatus: "Overdue",
            overdueBy: TimeSpan.FromHours(30),
            notificationSucceeds: true,
            cancellationToken);

        var result = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(0, result.Summary.ProcessedCount);
        Assert.Equal(1, result.Summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_WhenEscalationNotificationReturnsFalse_ReportsFailureAndPersistsOverdueStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueProcessingScenario.CreateAsync(
            priority: "High",
            initialStatus: "Open",
            overdueBy: TimeSpan.FromHours(24),
            notificationSucceeds: false,
            cancellationToken);

        var result = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(1, result.Summary.ProcessedCount);
        Assert.Equal(1, result.Summary.NotificationAttemptCount);
        Assert.Equal(1, result.Summary.NotificationFailureCount);
        Assert.Equal([scenario.WorkItemId], result.Summary.FailedNotificationWorkItemIds);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Equal("Overdue", await scenario.ReadPersistedStatusAsync(cancellationToken));
    }

    private sealed class OverdueProcessingScenario : IDisposable
    {
        private readonly WorkItemsApiFactory factory;
        private readonly HttpClient client;

        private OverdueProcessingScenario(WorkItemsApiFactory factory, Guid workItemId)
        {
            this.factory = factory;
            client = factory.CreateClient();
            WorkItemId = workItemId;
        }

        public Guid WorkItemId { get; }

        public IReadOnlyList<Guid> RegularOverdueNotificationWorkItemIds =>
            factory.Notifications.OverdueWorkItemIds;

        public IReadOnlyList<Guid> EscalationNotificationWorkItemIds =>
            factory.Notifications.EscalatedWorkItemIds;

        public static async Task<OverdueProcessingScenario> CreateAsync(
            string priority,
            string initialStatus,
            TimeSpan overdueBy,
            bool notificationSucceeds,
            CancellationToken cancellationToken)
        {
            var factory = new WorkItemsApiFactory(
                notificationHandler: (_, _) => Task.FromResult(notificationSucceeds));
            var workItem = new WorkItem
            {
                Id = Guid.NewGuid(),
                Title = "驗證逾期通知路由",
                Priority = priority,
                DueAtUtc = factory.UtcNow - overdueBy,
                CreatedAtUtc = factory.UtcNow.AddDays(-3)
            };

            if (initialStatus == "Overdue")
            {
                workItem.MarkOverdue();
            }
            else if (initialStatus != "Open")
            {
                factory.Dispose();
                throw new ArgumentOutOfRangeException(
                    nameof(initialStatus),
                    initialStatus,
                    "情境只接受 Open 或 Overdue 初始狀態。");
            }

            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
            database.WorkItems.Add(workItem);
            await database.SaveChangesAsync(cancellationToken);

            return new OverdueProcessingScenario(factory, workItem.Id);
        }

        public async Task<OverdueProcessingResult> ProcessOverdueAsync(
            CancellationToken cancellationToken)
        {
            using var response = await client.PostAsync(
                "/api/work-items/process-overdue",
                null,
                cancellationToken);
            var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
                cancellationToken: cancellationToken);

            return new OverdueProcessingResult(
                response.StatusCode,
                Assert.IsType<ProcessOverdueContract>(summary));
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

        public void Dispose()
        {
            client.Dispose();
            factory.Dispose();
        }
    }

    private sealed record OverdueProcessingResult(
        HttpStatusCode StatusCode,
        ProcessOverdueContract Summary);

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);
}
