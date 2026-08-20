using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ProcessOverdueAcceptanceTests
{
    private const string EscalationRoute = "Escalation";
    private const string OverdueRoute = "Overdue";

    private static readonly DateTimeOffset FixedUtcNow = DateTimeOffset.Parse(
        "2026-09-01T08:00:00.0009999Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    [Fact(DisplayName = "產品範例：剛好二十四小時的 High 項目使用升級通知")]
    public async Task ProcessOverdue_HighItemAtExactlyTwentyFourHours_UsesEscalationRoute()
    {
        await AssertProductExampleAsync(
            title: "剛好二十四小時",
            priority: "High",
            initialStatus: "Open",
            dueAtUtc: FixedUtcNow.AddHours(-24),
            notificationSucceeded: true,
            expectedRoute: EscalationRoute,
            expectedProcessedCount: 1,
            expectedFailureCount: 0,
            expectedFinalStatus: "Overdue",
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "產品範例：尚差一毫秒的 High 項目使用一般逾期通知")]
    public async Task ProcessOverdue_HighItemOneMillisecondBeforeEscalationBoundary_UsesOverdueRoute()
    {
        await AssertProductExampleAsync(
            title: "尚差一毫秒",
            priority: "High",
            initialStatus: "Open",
            dueAtUtc: FixedUtcNow.AddHours(-24).AddMilliseconds(1),
            notificationSucceeded: true,
            expectedRoute: OverdueRoute,
            expectedProcessedCount: 1,
            expectedFailureCount: 0,
            expectedFinalStatus: "Overdue",
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "產品範例：非 High 項目超過邊界仍使用一般逾期通知")]
    public async Task ProcessOverdue_NormalItemPastEscalationBoundary_UsesOverdueRoute()
    {
        await AssertProductExampleAsync(
            title: "非 High 超過邊界",
            priority: "Normal",
            initialStatus: "Open",
            dueAtUtc: FixedUtcNow.AddHours(-48),
            notificationSucceeded: true,
            expectedRoute: OverdueRoute,
            expectedProcessedCount: 1,
            expectedFailureCount: 0,
            expectedFinalStatus: "Overdue",
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "產品範例：已逾期的 High 項目重跑仍使用升級通知")]
    public async Task ProcessOverdue_AlreadyOverdueHighItem_UsesEscalationWithoutIncreasingProcessedCount()
    {
        await AssertProductExampleAsync(
            title: "已逾期項目重跑",
            priority: "High",
            initialStatus: "Overdue",
            dueAtUtc: FixedUtcNow.AddHours(-30),
            notificationSucceeded: true,
            expectedRoute: EscalationRoute,
            expectedProcessedCount: 0,
            expectedFailureCount: 0,
            expectedFinalStatus: "Overdue",
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "產品範例：升級通知失敗時回報失敗項目並保存逾期狀態")]
    public async Task ProcessOverdue_WhenEscalationFails_ReturnsFailureAndPersistsOverdueStatus()
    {
        await AssertProductExampleAsync(
            title: "升級通知失敗",
            priority: "High",
            initialStatus: "Open",
            dueAtUtc: FixedUtcNow.AddHours(-25),
            notificationSucceeded: false,
            expectedRoute: EscalationRoute,
            expectedProcessedCount: 1,
            expectedFailureCount: 1,
            expectedFinalStatus: "Overdue",
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Scenario：已逾期的高優先序項目重跑時仍再次升級通知")]
    public async Task ProcessOverdue_WhenHighItemIsRunTwice_EscalatesTwiceWithoutProcessingTwice()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(FixedUtcNow);
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            title: "連續重跑的 High 項目",
            priority: "High",
            initialStatus: "Open",
            dueAtUtc: FixedUtcNow.AddHours(-30));
        await SeedAsync(factory, workItem, cancellationToken);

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
        Assert.Equal(1, firstSummary.NotificationAttemptCount);
        Assert.Equal(0, firstSummary.NotificationFailureCount);
        Assert.Equal(0, secondSummary.ProcessedCount);
        Assert.Equal(1, secondSummary.NotificationAttemptCount);
        Assert.Equal(0, secondSummary.NotificationFailureCount);
        Assert.Equal(
            [workItem.Id, workItem.Id],
            factory.Notifications.EscalatedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);

        var persistedWorkItem = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        Assert.Equal("Overdue", persistedWorkItem.Status);
    }

    private static async Task AssertProductExampleAsync(
        string title,
        string priority,
        string initialStatus,
        DateTimeOffset dueAtUtc,
        bool notificationSucceeded,
        string expectedRoute,
        int expectedProcessedCount,
        int expectedFailureCount,
        string expectedFinalStatus,
        CancellationToken cancellationToken)
    {
        using var factory = new WorkItemsApiFactory(
            FixedUtcNow,
            (_, _) => Task.FromResult(notificationSucceeded));
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(title, priority, initialStatus, dueAtUtc);
        await SeedAsync(factory, workItem, cancellationToken);

        var persistedBeforeProcessing = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        var expectedPersistedDueAtUtc = DateTimeOffset.FromUnixTimeMilliseconds(
            dueAtUtc.ToUnixTimeMilliseconds());
        Assert.Equal(expectedPersistedDueAtUtc, persistedBeforeProcessing.DueAtUtc);
        Assert.Equal(initialStatus, persistedBeforeProcessing.Status);

        using var response = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(summary);
        Assert.Equal(expectedProcessedCount, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(expectedFailureCount, summary.NotificationFailureCount);
        Assert.Equal(
            expectedFailureCount == 0 ? [] : new[] { workItem.Id },
            summary.FailedNotificationWorkItemIds);
        AssertNotificationRoute(factory.Notifications, workItem.Id, expectedRoute);

        var persistedAfterProcessing = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        Assert.Equal(expectedFinalStatus, persistedAfterProcessing.Status);
    }

    private static void AssertNotificationRoute(
        RecordingNotificationGateway notifications,
        Guid workItemId,
        string expectedRoute)
    {
        switch (expectedRoute)
        {
            case EscalationRoute:
                Assert.Equal([workItemId], notifications.EscalatedWorkItemIds);
                Assert.Empty(notifications.OverdueWorkItemIds);
                break;
            case OverdueRoute:
                Assert.Equal([workItemId], notifications.OverdueWorkItemIds);
                Assert.Empty(notifications.EscalatedWorkItemIds);
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(expectedRoute),
                    expectedRoute,
                    "未知的通知路由。");
        }
    }

    private static WorkItem CreateWorkItem(
        string title,
        string priority,
        string initialStatus,
        DateTimeOffset dueAtUtc)
    {
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = priority,
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };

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
                    "未知的初始狀態。");
        }

        return workItem;
    }

    private static async Task SeedAsync(
        WorkItemsApiFactory factory,
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static async Task<PersistedWorkItem> ReadPersistedWorkItemAsync(
        WorkItemsApiFactory factory,
        Guid workItemId,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.WorkItems
            .AsNoTracking()
            .Where(workItem => workItem.Id == workItemId)
            .Select(workItem => new PersistedWorkItem(workItem.DueAtUtc, workItem.Status))
            .SingleAsync(cancellationToken);
    }

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);

    private sealed record PersistedWorkItem(DateTimeOffset DueAtUtc, string Status);
}
