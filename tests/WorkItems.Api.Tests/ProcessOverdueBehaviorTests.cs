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
    public async Task ProcessOverdue_HighPriorityAtTwentyFourHourBoundary_SendsEscalationNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "剛好逾期二十四小時",
            "Open",
            factory.UtcNow.AddHours(-24),
            priority: "High");
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([workItem.Id], factory.Notifications.EscalationAttemptedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueAttemptedWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_HighPriorityUnderTwentyFourHours_SendsOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "尚未逾期二十四小時",
            "Open",
            factory.UtcNow.AddHours(-24).AddMilliseconds(1),
            priority: "High");
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([workItem.Id], factory.Notifications.OverdueAttemptedWorkItemIds);
        Assert.Empty(factory.Notifications.EscalationAttemptedWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_NormalPriorityOverTwentyFourHours_SendsOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "一般優先序已長時間逾期",
            "Open",
            factory.UtcNow.AddDays(-2));
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([workItem.Id], factory.Notifications.OverdueAttemptedWorkItemIds);
        Assert.Empty(factory.Notifications.EscalationAttemptedWorkItemIds);
    }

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
    public async Task ProcessOverdue_WhenHighPriorityEscalationRunsAgain_AttemptsEscalationWithoutProcessingAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "升級通知重跑",
            "Open",
            factory.UtcNow.AddDays(-2),
            priority: "High");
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
        Assert.Equal(
            [workItem.Id, workItem.Id],
            factory.Notifications.EscalationAttemptedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueAttemptedWorkItemIds);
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
    public async Task ProcessOverdue_WithMixedNotificationResults_ReturnsCombinedStatisticsInAttemptOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (workItem, _) =>
                Task.FromResult(workItem.Title != "一般通知失敗"),
            escalationNotificationHandler: (workItem, _) =>
                Task.FromResult(workItem.Title != "升級通知失敗"));
        using var client = factory.CreateClient();
        var failedEscalation = CreateWorkItem(
            "升級通知失敗",
            "Open",
            factory.UtcNow.AddDays(-3),
            priority: "High");
        var successfulOverdue = CreateWorkItem(
            "一般通知成功",
            "Open",
            factory.UtcNow.AddHours(-2));
        var successfulEscalation = CreateWorkItem(
            "升級通知成功",
            "Open",
            factory.UtcNow.AddDays(-2),
            priority: "High");
        var failedOverdue = CreateWorkItem(
            "一般通知失敗",
            "Open",
            factory.UtcNow.AddHours(-1));
        await SeedAsync(
            factory,
            cancellationToken,
            failedEscalation,
            successfulOverdue,
            successfulEscalation,
            failedOverdue);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.NotNull(summary);
        Assert.Equal(4, summary.ProcessedCount);
        Assert.Equal(4, summary.NotificationAttemptCount);
        Assert.Equal(2, summary.NotificationFailureCount);
        var expectedFailedNotificationWorkItemIds = factory.Notifications.AttemptedWorkItemIds
            .Where(workItemId =>
                workItemId == failedEscalation.Id || workItemId == failedOverdue.Id)
            .ToArray();
        Assert.Equal(
            expectedFailedNotificationWorkItemIds,
            summary.FailedNotificationWorkItemIds);
        Assert.Equal(
            new[] { failedEscalation.Id, successfulEscalation.Id }.Order(),
            factory.Notifications.EscalationAttemptedWorkItemIds.Order());
        Assert.Equal(
            new[] { successfulOverdue.Id, failedOverdue.Id }.Order(),
            factory.Notifications.OverdueAttemptedWorkItemIds.Order());

        var statuses = await ReadStatusesAsync(factory, cancellationToken);
        Assert.All(
            new[] { failedEscalation, successfulOverdue, successfulEscalation, failedOverdue },
            workItem => Assert.Equal("Overdue", statuses[workItem.Id]));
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
    public async Task ProcessOverdue_WhenEscalationThrows_ReturnsInternalServerErrorAndDoesNotPersistStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            escalationNotificationHandler: (_, _) =>
                Task.FromException<bool>(new InvalidOperationException("升級通知供應端無法使用。")));
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "升級通知例外",
            "Open",
            factory.UtcNow.AddDays(-2),
            priority: "High");
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal([workItem.Id], factory.Notifications.EscalationAttemptedWorkItemIds);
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
    public async Task ProcessOverdue_WhenEscalationIsCanceled_PropagatesCancellationAndDoesNotPersistStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            escalationNotificationHandler: (_, token) =>
                Task.FromException<bool>(new OperationCanceledException(token)));
        var workItem = CreateWorkItem(
            "升級通知取消",
            "Open",
            factory.UtcNow.AddDays(-2),
            priority: "High");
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
        Assert.Equal([workItem.Id], factory.Notifications.EscalationAttemptedWorkItemIds);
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

    [Fact]
    public async Task ProcessOverdue_EscalatesBeforePersistingTheNewStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        WorkItemsApiFactory? factoryForCallback = null;
        string? persistedStatusDuringNotification = null;

        using var factory = new WorkItemsApiFactory(
            escalationNotificationHandler: async (workItem, token) =>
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
        var workItem = CreateWorkItem(
            "升級副作用順序",
            "Open",
            factory.UtcNow.AddDays(-2),
            priority: "High");
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Open", persistedStatusDuringNotification);
        Assert.Equal([workItem.Id], factory.Notifications.EscalationAttemptedWorkItemIds);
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

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);
}
