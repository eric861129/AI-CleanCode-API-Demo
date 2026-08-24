using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ProcessOverdueBehaviorTests
{
    [Fact]
    public async Task OverdueWorkItemProcessor_ProcessesDueItemsThroughItsSinglePublicEntryPoint()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var dueOpenItem = CreateWorkItem("邊界內新逾期", "Open", factory.UtcNow.AddHours(-2));
        var dueOverdueItem = CreateWorkItem("邊界內已逾期", "Overdue", factory.UtcNow.AddHours(-1));
        var futureItem = CreateWorkItem("邊界外未到期", "Open", factory.UtcNow.AddHours(1));
        await SeedAsync(factory, cancellationToken, dueOpenItem, dueOverdueItem, futureItem);

        await using var scope = factory.Services.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<OverdueWorkItemProcessor>();

        var summary = await processor.ProcessAsync(cancellationToken);

        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(2, summary.NotificationAttemptCount);
        Assert.Equal(0, summary.NotificationFailureCount);
        Assert.Empty(summary.FailedNotificationWorkItemIds);
        Assert.Equal(
            new[] { dueOpenItem.Id, dueOverdueItem.Id }.Order().ToArray(),
            factory.Notifications.AttemptedWorkItemIds.Order().ToArray());
    }

    [Fact]
    public async Task ProcessOverdue_ChangesOnlyDueIncompleteItemsAndReturnsStableSummary()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var dueOpenItem = CreateWorkItem("已到期", "Open", factory.UtcNow.AddDays(-2));
        var dueOverdueItem = CreateWorkItem("已逾期", "Overdue", factory.UtcNow.AddDays(-1));
        var futureItem = CreateWorkItem("尚未到期", "Open", factory.UtcNow.AddDays(1));
        var completedItem = CreateWorkItem("已完成", "Completed", factory.UtcNow.AddDays(-3));
        await SeedAsync(factory, cancellationToken, dueOpenItem, dueOverdueItem, futureItem, completedItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var summary = JsonSerializer.Deserialize<ProcessOverdueContract>(
            body,
            JsonSerializerOptions.Web);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(summary);
        Assert.Equal(
            [
                "failedNotificationWorkItemIds",
                "notificationAttemptCount",
                "notificationFailureCount",
                "processedCount"
            ],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(2, summary.NotificationAttemptCount);
        Assert.Equal(0, summary.NotificationFailureCount);
        Assert.Empty(summary.FailedNotificationWorkItemIds);
        Assert.Equal(
            new[] { dueOpenItem.Id, dueOverdueItem.Id }.Order().ToArray(),
            factory.Notifications.AttemptedWorkItemIds.Order().ToArray());

        var statuses = await ReadStatusesAsync(factory, cancellationToken);
        Assert.Equal("Overdue", statuses[dueOpenItem.Id]);
        Assert.Equal("Overdue", statuses[dueOverdueItem.Id]);
        Assert.Equal("Open", statuses[futureItem.Id]);
        Assert.Equal("Completed", statuses[completedItem.Id]);
    }

    [Fact]
    public async Task ProcessOverdue_WhenRunAgain_AttemptsNotificationAgainWithoutProcessingAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem("重跑基準", "Open", factory.UtcNow.AddHours(-1));
        await SeedAsync(factory, cancellationToken, workItem);

        using var firstResponse = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        using var secondResponse = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var firstSummary = await firstResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);
        var secondSummary = await secondResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.NotNull(firstSummary);
        Assert.NotNull(secondSummary);
        Assert.Equal(1, firstSummary.ProcessedCount);
        Assert.Equal(1, firstSummary.NotificationAttemptCount);
        Assert.Equal(0, secondSummary.ProcessedCount);
        Assert.Equal(1, secondSummary.NotificationAttemptCount);
        Assert.Equal([workItem.Id, workItem.Id], factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_HighPriorityExactly24HoursOverdue_UsesEscalationNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "高優先序剛好逾期二十四小時",
                priority: "High",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.FromHours(24))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_HighPriorityOneMillisecondBefore24HourBoundary_UsesRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "高優先序距升級邊界一毫秒",
                priority: "High",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.FromHours(24) - TimeSpan.FromMilliseconds(1))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_NormalPriorityMoreThan24HoursOverdue_UsesRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "一般優先序逾期超過二十四小時",
                priority: "Normal",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.FromHours(25))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_NormalPriorityExactly72HoursOverdue_UsesEscalationNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "一般優先序剛好逾期七十二小時",
                priority: "Normal",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.FromHours(72))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_NormalPriorityOneMillisecondBefore72HourBoundary_UsesRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "一般優先序距升級邊界一毫秒",
                priority: "Normal",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.FromHours(72) - TimeSpan.FromMilliseconds(1))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ProcessOverdue_UnassignedNormalPriorityExactlyDue_UsesEscalationNotification(
        string? assignee)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "未指派的一般優先序剛好到期",
                priority: "Normal",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.Zero)
            .AssignedTo(assignee)
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_AssignedNormalPriorityExactlyDue_UsesRegularOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "已指派的一般優先序剛好到期",
                priority: "Normal",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.Zero)
            .AssignedTo("dispatch-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Empty(scenario.EscalationNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_AlreadyOverdueHighPriority_WhenRunAgain_UsesEscalationWithoutIncreasingProcessedCount()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "已逾期高優先序重跑",
                priority: "High",
                initialStatus: "Overdue")
            .OverdueFor(TimeSpan.FromHours(24))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: true)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(0, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_WhenEscalationNotificationReturnsFalse_ReportsFailureAndPersistsOverdueStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var scenario = await OverdueBehaviorScenario
            .ForWorkItem(
                title: "升級通知失敗仍保存逾期狀態",
                priority: "High",
                initialStatus: "Open")
            .OverdueFor(TimeSpan.FromHours(25))
            .AssignedTo("priority-owner@example.test")
            .NotificationReturns(succeeded: false)
            .StartAsync(cancellationToken);

        var summary = await scenario.ProcessOverdueAsync(cancellationToken);

        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal([scenario.WorkItemId], summary.FailedNotificationWorkItemIds);
        Assert.Equal([scenario.WorkItemId], scenario.EscalationNotificationWorkItemIds);
        Assert.Empty(scenario.RegularOverdueNotificationWorkItemIds);
        Assert.Equal("Overdue", await scenario.ReadPersistedStatusAsync(cancellationToken));
    }

    [Fact]
    public async Task ProcessOverdue_WhenNotificationsFail_ReturnsFailedIdsInAttemptOrderAndPersistsStatuses()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (workItem, _) =>
                Task.FromResult(!workItem.Title.StartsWith("通知失敗", StringComparison.Ordinal)));
        using var client = factory.CreateClient();
        var firstFailedItem = CreateWorkItem("通知失敗一", "Open", factory.UtcNow.AddHours(-3));
        var successfulItem = CreateWorkItem("通知成功", "Open", factory.UtcNow.AddHours(-2));
        var secondFailedItem = CreateWorkItem("通知失敗二", "Open", factory.UtcNow.AddHours(-1));
        await SeedAsync(
            factory,
            cancellationToken,
            firstFailedItem,
            successfulItem,
            secondFailedItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.NotNull(summary);
        Assert.Equal(3, summary.ProcessedCount);
        Assert.Equal(3, summary.NotificationAttemptCount);
        Assert.Equal(2, summary.NotificationFailureCount);
        var expectedFailedNotificationWorkItemIds = factory.Notifications.AttemptedWorkItemIds
            .Where(workItemId =>
                workItemId == firstFailedItem.Id || workItemId == secondFailedItem.Id)
            .ToArray();
        Assert.Equal(
            expectedFailedNotificationWorkItemIds,
            summary.FailedNotificationWorkItemIds);

        var statuses = await ReadStatusesAsync(factory, cancellationToken);
        Assert.Equal("Overdue", statuses[firstFailedItem.Id]);
        Assert.Equal("Overdue", statuses[successfulItem.Id]);
        Assert.Equal("Overdue", statuses[secondFailedItem.Id]);
    }

    [Fact]
    public async Task ProcessOverdue_WhenNotificationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromException<bool>(new InvalidOperationException("通知供應端無法使用。")));
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem("通知例外", "Open", factory.UtcNow.AddHours(-1));
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var statuses = await ReadStatusesAsync(factory, cancellationToken);
        Assert.Equal("Open", statuses[workItem.Id]);
    }

    [Fact]
    public async Task ProcessOverdue_WhenNotificationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, token) =>
                Task.FromException<bool>(new OperationCanceledException(token)));
        var workItem = CreateWorkItem("通知取消", "Open", factory.UtcNow.AddHours(-1));
        await SeedAsync(factory, cancellationToken, workItem);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var controller = new WorkItemsController(
            database,
            new FixedTimeProvider(factory.UtcNow),
            new OverdueWorkItemProcessor(
                database,
                factory.Notifications,
                new FixedTimeProvider(factory.UtcNow)));

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => controller.ProcessOverdue(cancellationToken));

        Assert.Equal(cancellationToken, exception.CancellationToken);
        database.ChangeTracker.Clear();
        var persistedStatus = await database.WorkItems
            .AsNoTracking()
            .Where(candidate => candidate.Id == workItem.Id)
            .Select(candidate => candidate.Status)
            .SingleAsync(cancellationToken);
        Assert.Equal("Open", persistedStatus);
    }

    [Fact]
    public async Task ProcessOverdue_NotifiesBeforePersistingTheNewStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        WorkItemsApiFactory? factoryForCallback = null;
        string? persistedStatusDuringNotification = null;

        using var factory = new WorkItemsApiFactory(
            notificationHandler: async (workItem, token) =>
            {
                await using var scope = factoryForCallback!.Services.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
                persistedStatusDuringNotification = await database.WorkItems
                    .AsNoTracking()
                    .Where(candidate => candidate.Id == workItem.Id)
                    .Select(candidate => candidate.Status)
                    .SingleAsync(token);
                return true;
            });
        factoryForCallback = factory;

        using var client = factory.CreateClient();
        var workItem = CreateWorkItem("副作用順序", "Open", factory.UtcNow.AddMinutes(-30));
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Open", persistedStatusDuringNotification);
        var statuses = await ReadStatusesAsync(factory, cancellationToken);
        Assert.Equal("Overdue", statuses[workItem.Id]);
    }

    private static WorkItem CreateWorkItem(
        string title,
        string status,
        DateTimeOffset dueAtUtc,
        string priority = "Normal")
    {
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };

        switch (status)
        {
            case "Open":
                break;
            case "Overdue":
                workItem.MarkOverdue();
                break;
            case "Completed":
                workItem.Complete();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "未知的測試狀態。");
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

    private static async Task<Dictionary<Guid, string>> ReadStatusesAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.WorkItems
            .AsNoTracking()
            .ToDictionaryAsync(item => item.Id, item => item.Status, cancellationToken);
    }

    private static async Task SetAssigneeAsync(
        WorkItemsApiFactory factory,
        Guid workItemId,
        string? assignee,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        await database.WorkItems
            .Where(workItem => workItem.Id == workItemId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(workItem => workItem.Assignee, assignee),
                cancellationToken);
    }

    private sealed class OverdueBehaviorScenario : IDisposable
    {
        private readonly WorkItemsApiFactory factory;
        private readonly HttpClient client;

        private OverdueBehaviorScenario(
            WorkItemsApiFactory factory,
            HttpClient client,
            Guid workItemId)
        {
            this.factory = factory;
            this.client = client;
            WorkItemId = workItemId;
        }

        public Guid WorkItemId { get; }

        public IReadOnlyList<Guid> RegularOverdueNotificationWorkItemIds =>
            factory.Notifications.OverdueWorkItemIds;

        public IReadOnlyList<Guid> EscalationNotificationWorkItemIds =>
            factory.Notifications.EscalatedWorkItemIds;

        public static OverdueBehaviorScenarioBuilder ForWorkItem(
            string title,
            string priority,
            string initialStatus) =>
            new(title, priority, initialStatus);

        public async Task<ProcessOverdueContract> ProcessOverdueAsync(
            CancellationToken cancellationToken)
        {
            using var response = await client.PostAsync(
                "/api/work-items/process-overdue",
                null,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
                       cancellationToken: cancellationToken)
                   ?? throw new InvalidOperationException("逾期處理回應不得為空。");
        }

        public async Task<string> ReadPersistedStatusAsync(CancellationToken cancellationToken)
        {
            var statuses = await ReadStatusesAsync(factory, cancellationToken);
            return statuses[WorkItemId];
        }

        public void Dispose()
        {
            client.Dispose();
            factory.Dispose();
        }

        public sealed class OverdueBehaviorScenarioBuilder(
            string title,
            string priority,
            string initialStatus)
        {
            private TimeSpan? overdueDuration;
            private bool? notificationSucceeded;
            private bool assigneeConfigured;
            private string? assignee;

            public OverdueBehaviorScenarioBuilder OverdueFor(TimeSpan duration)
            {
                overdueDuration = duration;
                return this;
            }

            public OverdueBehaviorScenarioBuilder NotificationReturns(bool succeeded)
            {
                notificationSucceeded = succeeded;
                return this;
            }

            public OverdueBehaviorScenarioBuilder AssignedTo(string? configuredAssignee)
            {
                assigneeConfigured = true;
                assignee = configuredAssignee;
                return this;
            }

            public async Task<OverdueBehaviorScenario> StartAsync(
                CancellationToken cancellationToken)
            {
                var configuredOverdueDuration = overdueDuration ??
                    throw new InvalidOperationException("測試情境必須指定逾期時間。");
                var configuredNotificationResult = notificationSucceeded ??
                    throw new InvalidOperationException("測試情境必須指定通知結果。");
                var factory = new WorkItemsApiFactory(
                    notificationHandler: (_, _) =>
                        Task.FromResult(configuredNotificationResult));
                HttpClient? client = null;

                try
                {
                    var workItem = CreateWorkItem(
                        title,
                        initialStatus,
                        factory.UtcNow.Subtract(configuredOverdueDuration),
                        priority);
                    await SeedAsync(factory, cancellationToken, workItem);
                    if (assigneeConfigured)
                    {
                        await SetAssigneeAsync(
                            factory,
                            workItem.Id,
                            assignee,
                            cancellationToken);
                    }

                    client = factory.CreateClient();
                    return new OverdueBehaviorScenario(factory, client, workItem.Id);
                }
                catch
                {
                    client?.Dispose();
                    factory.Dispose();
                    throw;
                }
            }
        }
    }

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);
}
