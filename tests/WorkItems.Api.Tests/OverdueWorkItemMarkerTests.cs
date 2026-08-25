using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.WorkItemLifecycle;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class OverdueWorkItemMarkerTests
{
    [Fact]
    public async Task MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync_DoesNotDispatchNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var dueWorkItem = CreateWorkItem(
            "獨立執行逾期判定",
            factory.UtcNow.AddHours(-1),
            factory.UtcNow);
        dueWorkItem.AssignTo("owner@example.test");
        var futureWorkItem = CreateWorkItem(
            "尚未到期",
            factory.UtcNow.AddHours(1),
            factory.UtcNow);
        await SeedAsync(factory, cancellationToken, dueWorkItem, futureWorkItem);

        await using var scope = factory.Services.CreateAsyncScope();
        var marker = scope.ServiceProvider.GetRequiredService<IOverdueWorkItemMarker>();

        var processedCount = await marker
            .MarkDueWorkItemsOverdueAndCreateNotificationOutboxesAsync(cancellationToken);

        Assert.Equal(1, processedCount);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);

        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.ChangeTracker.Clear();
        var statuses = await database.WorkItems
            .AsNoTracking()
            .ToDictionaryAsync(
                workItem => workItem.Id,
                workItem => workItem.Status,
                cancellationToken);
        var outbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);

        Assert.Equal("Overdue", statuses[dueWorkItem.Id]);
        Assert.Equal("Open", statuses[futureWorkItem.Id]);
        Assert.Equal(dueWorkItem.Id, outbox.WorkItemId);
        Assert.Equal("Overdue", outbox.NotificationKind);
        Assert.Equal("Pending", outbox.Status);
    }

    private static WorkItem CreateWorkItem(
        string title,
        DateTimeOffset dueAtUtc,
        DateTimeOffset createdAtUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = createdAtUtc
        };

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
}
