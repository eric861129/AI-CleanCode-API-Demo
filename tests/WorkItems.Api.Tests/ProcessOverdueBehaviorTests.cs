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
    public async Task ProcessOverdue_HighPriorityDelayedForAtLeastTwentyFourHours_UsesEscalationNotificationOnEveryRun()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (workItem, _) =>
                Task.FromResult(!workItem.Title.StartsWith("升級通知失敗", StringComparison.Ordinal)));
        using var client = factory.CreateClient();
        var highAtBoundary = CreateWorkItem(
            "升級通知失敗：剛好延遲二十四小時",
            "Open",
            factory.UtcNow.AddHours(-24),
            "High");
        var highPastBoundary = CreateWorkItem(
            "升級通知成功：已延遲超過二十四小時",
            "Overdue",
            factory.UtcNow.AddHours(-48),
            "High");
        await SeedAsync(factory, cancellationToken, highAtBoundary, highPastBoundary);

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

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.NotNull(firstSummary);
        Assert.NotNull(secondSummary);
        Assert.Equal(1, firstSummary.ProcessedCount);
        Assert.Equal(2, firstSummary.NotificationAttemptCount);
        Assert.Equal(1, firstSummary.NotificationFailureCount);
        Assert.Equal([highAtBoundary.Id], firstSummary.FailedNotificationWorkItemIds);
        Assert.Equal(0, secondSummary.ProcessedCount);
        Assert.Equal(2, secondSummary.NotificationAttemptCount);
        Assert.Equal(1, secondSummary.NotificationFailureCount);
        Assert.Equal([highAtBoundary.Id], secondSummary.FailedNotificationWorkItemIds);
        Assert.Equal(
            new[]
            {
                highAtBoundary.Id,
                highAtBoundary.Id,
                highPastBoundary.Id,
                highPastBoundary.Id
            }.Order().ToArray(),
            factory.Notifications.EscalatedWorkItemIds.Order().ToArray());
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);

        var statuses = await ReadStatusesAsync(factory, cancellationToken);
        Assert.Equal("Overdue", statuses[highAtBoundary.Id]);
        Assert.Equal("Overdue", statuses[highPastBoundary.Id]);
    }

    [Fact]
    public async Task ProcessOverdue_HighPriorityDelayedForLessThanTwentyFourHours_UsesOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var highBeforeBoundary = CreateWorkItem(
            "尚未延遲滿二十四小時",
            "Open",
            factory.UtcNow.AddHours(-24).AddMilliseconds(1),
            "High");
        await SeedAsync(factory, cancellationToken, highBeforeBoundary);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(summary);
        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([highBeforeBoundary.Id], factory.Notifications.OverdueWorkItemIds);
        Assert.Empty(factory.Notifications.EscalatedWorkItemIds);
    }

    [Fact]
    public async Task ProcessOverdue_NormalPriorityDelayedPastTwentyFourHours_UsesOverdueNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var normalPastBoundary = CreateWorkItem(
            "一般優先序已延遲超過二十四小時",
            "Open",
            factory.UtcNow.AddHours(-48),
            "Normal");
        await SeedAsync(factory, cancellationToken, normalPastBoundary);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(summary);
        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([normalPastBoundary.Id], factory.Notifications.OverdueWorkItemIds);
        Assert.Empty(factory.Notifications.EscalatedWorkItemIds);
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

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);
}
