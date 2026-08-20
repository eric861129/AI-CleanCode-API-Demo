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
    private const string ProcessOverdueRoute = "/api/work-items/process-overdue";

    private static readonly DateTimeOffset FixedUtcNow = DateTimeOffset.Parse(
        "2026-09-01T08:00:00.0009999Z",
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    /// <summary>
    /// 取得產品範例表中的通知路由與摘要案例。
    /// </summary>
    public static TheoryData<string, string, string, TimeSpan, bool, string, int, int>
        ProductExamples =>
        new()
        {
            {
                "剛好二十四小時",
                "High",
                "Open",
                TimeSpan.FromHours(-24),
                true,
                "Escalation",
                1,
                0
            },
            {
                "尚差一毫秒",
                "High",
                "Open",
                TimeSpan.FromHours(-24) + TimeSpan.FromMilliseconds(1),
                true,
                "Overdue",
                1,
                0
            },
            {
                "非 High 超過邊界",
                "Normal",
                "Open",
                TimeSpan.FromHours(-48),
                true,
                "Overdue",
                1,
                0
            },
            {
                "已逾期項目重跑",
                "High",
                "Overdue",
                TimeSpan.FromHours(-30),
                true,
                "Escalation",
                0,
                0
            },
            {
                "升級通知失敗",
                "High",
                "Open",
                TimeSpan.FromHours(-25),
                false,
                "Escalation",
                1,
                1
            }
        };

    [Theory]
    [MemberData(nameof(ProductExamples))]
    public async Task ProcessOverdue_UsesRouteAndSummaryFromProductExample(
        string example,
        string priority,
        string initialStatus,
        TimeSpan dueAtOffset,
        bool notificationResult,
        string expectedRoute,
        int expectedProcessedCount,
        int expectedFailureCount)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            FixedUtcNow,
            (_, _) => Task.FromResult(notificationResult));
        using var client = factory.CreateClient();
        var dueAtUtc = FixedUtcNow.Add(dueAtOffset);
        var workItem = CreateWorkItem(example, priority, initialStatus, dueAtUtc);
        await SeedAsync(factory, cancellationToken, workItem);
        var persistedDueAtUtc = await ReadDueAtUtcAsync(
            factory,
            cancellationToken,
            workItem.Id);
        Assert.Equal(dueAtUtc.ToUnixTimeMilliseconds(), persistedDueAtUtc.ToUnixTimeMilliseconds());

        using var response = await client.PostAsync(
            ProcessOverdueRoute,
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
            notificationResult ? [] : [workItem.Id],
            summary.FailedNotificationWorkItemIds);
        Assert.Equal([workItem.Id], ReadRouteWorkItemIds(factory, expectedRoute));
        Assert.Empty(ReadOtherRouteWorkItemIds(factory, expectedRoute));
        Assert.Equal(
            "Overdue",
            await ReadStatusAsync(factory, cancellationToken, workItem.Id));
    }

    [Fact]
    public async Task ProcessOverdue_WhenHighItemIsRunTwice_EscalatesTwiceWithoutProcessingTwice()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(FixedUtcNow);
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(
            "已逾期的高優先序項目重跑",
            "High",
            "Open",
            FixedUtcNow.AddHours(-30));
        await SeedAsync(factory, cancellationToken, workItem);

        using var firstResponse = await client.PostAsync(
            ProcessOverdueRoute,
            null,
            cancellationToken);
        var firstSummary = await firstResponse.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);
        using var secondResponse = await client.PostAsync(
            ProcessOverdueRoute,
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
            [workItem.Id, workItem.Id],
            factory.Notifications.EscalatedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);
        Assert.Equal(
            "Overdue",
            await ReadStatusAsync(factory, cancellationToken, workItem.Id));
    }

    [Fact]
    public async Task ProcessOverdue_WhenEscalationFails_ReturnsFailedIdAndPersistsOverdueStatus()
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
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PostAsync(
            ProcessOverdueRoute,
            null,
            cancellationToken);
        var summary = await response.Content.ReadFromJsonAsync<ProcessOverdueContract>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(summary);
        Assert.Equal(1, summary.ProcessedCount);
        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        Assert.Equal([workItem.Id], summary.FailedNotificationWorkItemIds);
        Assert.Equal([workItem.Id], factory.Notifications.EscalatedWorkItemIds);
        Assert.Empty(factory.Notifications.OverdueWorkItemIds);
        Assert.Equal(
            "Overdue",
            await ReadStatusAsync(factory, cancellationToken, workItem.Id));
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
                    "未知的驗收測試狀態。");
        }

        return workItem;
    }

    private static async Task SeedAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken,
        WorkItem workItem)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static async Task<DateTimeOffset> ReadDueAtUtcAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken,
        Guid workItemId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.WorkItems
            .AsNoTracking()
            .Where(workItem => workItem.Id == workItemId)
            .Select(workItem => workItem.DueAtUtc)
            .SingleAsync(cancellationToken);
    }

    private static async Task<string> ReadStatusAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken,
        Guid workItemId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.WorkItems
            .AsNoTracking()
            .Where(workItem => workItem.Id == workItemId)
            .Select(workItem => workItem.Status)
            .SingleAsync(cancellationToken);
    }

    private static IReadOnlyList<Guid> ReadRouteWorkItemIds(
        WorkItemsApiFactory factory,
        string route) =>
        route switch
        {
            "Escalation" => factory.Notifications.EscalatedWorkItemIds,
            "Overdue" => factory.Notifications.OverdueWorkItemIds,
            _ => throw new ArgumentOutOfRangeException(nameof(route), route, "未知的通知路由。")
        };

    private static IReadOnlyList<Guid> ReadOtherRouteWorkItemIds(
        WorkItemsApiFactory factory,
        string route) =>
        route switch
        {
            "Escalation" => factory.Notifications.OverdueWorkItemIds,
            "Overdue" => factory.Notifications.EscalatedWorkItemIds,
            _ => throw new ArgumentOutOfRangeException(nameof(route), route, "未知的通知路由。")
        };

    private sealed record ProcessOverdueContract(
        int ProcessedCount,
        int NotificationAttemptCount,
        int NotificationFailureCount,
        Guid[] FailedNotificationWorkItemIds);
}
