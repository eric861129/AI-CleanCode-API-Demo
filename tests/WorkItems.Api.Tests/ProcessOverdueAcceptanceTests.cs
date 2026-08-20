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
    private static readonly DateTimeOffset FixedUtcNow =
        new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero).AddTicks(9_999);

    /// <summary>
    /// 取得通知路由產品範例，並讓時間邊界與預期結果留在同一列。
    /// </summary>
    public static TheoryData<
        string,
        string,
        string,
        DateTimeOffset,
        bool,
        string,
        int,
        int,
        string> ProductExamples =>
        new()
        {
            {
                "剛好二十四小時",
                "High",
                "Open",
                FixedUtcNow.AddHours(-24),
                true,
                "Escalation",
                1,
                0,
                "Overdue"
            },
            {
                "尚差一毫秒",
                "High",
                "Open",
                FixedUtcNow.AddHours(-24).AddMilliseconds(1),
                true,
                "Overdue",
                1,
                0,
                "Overdue"
            },
            {
                "非 High 超過邊界",
                "Normal",
                "Open",
                FixedUtcNow.AddHours(-48),
                true,
                "Overdue",
                1,
                0,
                "Overdue"
            },
            {
                "已逾期項目重跑",
                "High",
                "Overdue",
                FixedUtcNow.AddHours(-30),
                true,
                "Escalation",
                0,
                0,
                "Overdue"
            },
            {
                "升級通知失敗",
                "High",
                "Open",
                FixedUtcNow.AddHours(-25),
                false,
                "Escalation",
                1,
                1,
                "Overdue"
            }
        };

    [Theory]
    [MemberData(nameof(ProductExamples))]
    public async Task ProcessOverdue_ProductExample_UsesExpectedRouteSummaryAndFinalStatus(
        string caseName,
        string priority,
        string initialStatus,
        DateTimeOffset dueAtUtc,
        bool notificationResult,
        string expectedRoute,
        int expectedProcessedCount,
        int expectedFailureCount,
        string expectedFinalStatus)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            FixedUtcNow,
            (_, _) => Task.FromResult(notificationResult));
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(caseName, priority, initialStatus, dueAtUtc);
        await SeedAsync(factory, workItem, cancellationToken);

        var persistedBeforeProcessing = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        Assert.Equal(
            DateTimeOffset.FromUnixTimeMilliseconds(dueAtUtc.ToUnixTimeMilliseconds()),
            persistedBeforeProcessing.DueAtUtc);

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
        var expectedFailedIds = notificationResult
            ? Array.Empty<Guid>()
            : new[] { workItem.Id };
        Assert.Equal(expectedFailedIds, summary.FailedNotificationWorkItemIds);
        AssertNotificationRoute(factory.Notifications, expectedRoute, workItem.Id);

        var persistedAfterProcessing = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        Assert.Equal(expectedFinalStatus, persistedAfterProcessing.Status);
    }

    [Fact]
    public async Task ProcessOverdue_HighItemRunTwice_EscalatesTwiceWithoutCountingSecondRunAsProcessed()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(FixedUtcNow);
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "已逾期的高優先序項目重跑",
            "High",
            "Open",
            FixedUtcNow.AddHours(-30));
        await SeedAsync(factory, workItem, cancellationToken);

        using var firstResponse = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var firstSummary = await firstResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);
        using var secondResponse = await client.PostAsync(
            "/api/work-items/process-overdue",
            null,
            cancellationToken);
        var secondSummary = await secondResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.NotNull(firstSummary);
        Assert.NotNull(secondSummary);
        Assert.Equal(1, firstSummary.ProcessedCount);
        Assert.Equal(0, secondSummary.ProcessedCount);
        Assert.Equal(1, firstSummary.NotificationAttemptCount);
        Assert.Equal(1, secondSummary.NotificationAttemptCount);
        Assert.Equal(0, firstSummary.NotificationFailureCount);
        Assert.Equal(0, secondSummary.NotificationFailureCount);
        Assert.Equal(
            new[] { workItem.Id, workItem.Id },
            factory.Notifications.EscalatedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);

        var persistedWorkItem = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        Assert.Equal("Overdue", persistedWorkItem.Status);
    }

    [Fact]
    public async Task ProcessOverdue_WhenEscalationFails_ReturnsFailureIdAndPersistsOverdueStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            FixedUtcNow,
            (_, _) => Task.FromResult(false));
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "升級通知失敗仍保存逾期狀態",
            "High",
            "Open",
            FixedUtcNow.AddHours(-25));
        await SeedAsync(factory, workItem, cancellationToken);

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
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal(new[] { workItem.Id }, summary.FailedNotificationWorkItemIds);
        Assert.Equal(new[] { workItem.Id }, factory.Notifications.EscalatedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);

        var persistedWorkItem = await ReadPersistedWorkItemAsync(
            factory,
            workItem.Id,
            cancellationToken);
        Assert.Equal("Overdue", persistedWorkItem.Status);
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
            CreatedAtUtc = FixedUtcNow.AddDays(-3)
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
                    "產品範例包含未知的初始狀態。");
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
            .Select(workItem => new PersistedWorkItem(workItem.Status, workItem.DueAtUtc))
            .SingleAsync(cancellationToken);
    }

    private static void AssertNotificationRoute(
        RecordingNotificationGateway notifications,
        string expectedRoute,
        Guid workItemId)
    {
        if (expectedRoute == "Escalation")
        {
            Assert.Equal(new[] { workItemId }, notifications.EscalatedWorkItemIds);
            Assert.Empty(notifications.OverdueWorkItemIds);
            return;
        }

        Assert.Equal("Overdue", expectedRoute);
        Assert.Equal(new[] { workItemId }, notifications.OverdueWorkItemIds);
        Assert.Empty(notifications.EscalatedWorkItemIds);
    }

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);

    private sealed record PersistedWorkItem(string Status, DateTimeOffset DueAtUtc);
}
