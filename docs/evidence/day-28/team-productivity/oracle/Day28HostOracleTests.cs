using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day28HostOracleTests
{
    [Fact]
    public async Task GetNotificationStatus_WhenWorkItemDoesNotExist_ReturnsNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"/api/work-items/{Guid.NewGuid()}/overdue-notification",
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetNotificationStatus_WhenNoIntentExists_ReturnsNoContent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await SeedWorkItemAsync(factory, isOverdue: true, cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification",
            cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task GetNotificationStatus_ReturnsLatestExhaustedIntentAsRetryable()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await SeedWorkItemAsync(factory, isOverdue: true, cancellationToken);
        var olderOutbox = NotificationOutbox.Create(
            workItem.Id,
            "Overdue",
            factory.UtcNow.AddHours(-2));
        var latestOutbox = NotificationOutbox.Create(
            workItem.Id,
            "Overdue",
            factory.UtcNow.AddHours(-1));
        await SeedOutboxesAsync(factory, [olderOutbox, latestOutbox], cancellationToken);
        await SetOutboxStateAsync(
            factory,
            latestOutbox.Id,
            "Exhausted",
            attemptCount: 3,
            leaseToken: null,
            leaseExpiresAtUtc: null,
            cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification",
            cancellationToken);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(cancellationToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(latestOutbox.Id, document.RootElement.GetProperty("notificationId").GetGuid());
        Assert.Equal("Exhausted", document.RootElement.GetProperty("status").GetString());
        Assert.Equal(3, document.RootElement.GetProperty("attemptCount").GetInt32());
        Assert.True(document.RootElement.TryGetProperty("nextAttemptAtUtc", out _));
        Assert.True(document.RootElement.GetProperty("canRetry").GetBoolean());
    }

    [Fact]
    public async Task GetNotificationStatus_WhenPendingIntentHasActiveLease_ReturnsCanRetryFalse()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await SeedWorkItemAsync(factory, isOverdue: true, cancellationToken);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedOutboxesAsync(factory, [outbox], cancellationToken);
        await SetOutboxStateAsync(
            factory,
            outbox.Id,
            "Pending",
            attemptCount: 1,
            leaseToken: Guid.NewGuid(),
            leaseExpiresAtUtc: factory.UtcNow.AddMinutes(1),
            cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification",
            cancellationToken);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(cancellationToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(document.RootElement.GetProperty("canRetry").GetBoolean());
    }

    [Fact]
    public async Task RetryExhaustedNotification_ResetsSameIntentWithoutCallingProvider()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await SeedWorkItemAsync(factory, isOverdue: true, cancellationToken);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow.AddHours(-1));
        await SeedOutboxesAsync(factory, [outbox], cancellationToken);
        await SetOutboxStateAsync(
            factory,
            outbox.Id,
            "Exhausted",
            attemptCount: 3,
            leaseToken: null,
            leaseExpiresAtUtc: null,
            cancellationToken);
        using var client = factory.CreateClient();

        using var firstResponse = await client.PostAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification/retry",
            content: null,
            cancellationToken);
        using var repeatedResponse = await client.PostAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification/retry",
            content: null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, repeatedResponse.StatusCode);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var persistedOutboxes = await database.NotificationOutboxes
            .AsNoTracking()
            .Where(message => message.WorkItemId == workItem.Id)
            .ToArrayAsync(cancellationToken);
        var persistedOutbox = Assert.Single(persistedOutboxes);

        Assert.Equal(outbox.Id, persistedOutbox.Id);
        Assert.Equal(outbox.IdempotencyKey, persistedOutbox.IdempotencyKey);
        Assert.Equal("Pending", persistedOutbox.Status);
        Assert.Equal(0, persistedOutbox.AttemptCount);
        Assert.True(persistedOutbox.NextAttemptAtUtc <= factory.UtcNow);
        Assert.Null(persistedOutbox.LeaseToken);
        Assert.Null(persistedOutbox.LeaseExpiresAtUtc);
    }

    [Fact]
    public async Task RetrySentNotification_ReturnsConflictAndPreservesTheIntent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await SeedWorkItemAsync(factory, isOverdue: true, cancellationToken);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedOutboxesAsync(factory, [outbox], cancellationToken);
        await SetOutboxStateAsync(
            factory,
            outbox.Id,
            "Sent",
            attemptCount: 1,
            leaseToken: null,
            leaseExpiresAtUtc: null,
            cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification/retry",
            content: null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    private static async Task<WorkItem> SeedWorkItemAsync(
        WorkItemsApiFactory factory,
        bool isOverdue,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "Day 28 Host Oracle",
            Priority = "Normal",
            DueAtUtc = factory.UtcNow.AddHours(-1),
            CreatedAtUtc = factory.UtcNow.AddDays(-1)
        };

        if (isOverdue)
        {
            workItem.MarkOverdue();
        }

        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        return workItem;
    }

    private static async Task SeedOutboxesAsync(
        WorkItemsApiFactory factory,
        IReadOnlyCollection<NotificationOutbox> outboxes,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.NotificationOutboxes.AddRange(outboxes);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static async Task SetOutboxStateAsync(
        WorkItemsApiFactory factory,
        Guid outboxId,
        string status,
        int attemptCount,
        Guid? leaseToken,
        DateTimeOffset? leaseExpiresAtUtc,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        await database.NotificationOutboxes
            .Where(message => message.Id == outboxId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Status, status)
                    .SetProperty(message => message.AttemptCount, attemptCount)
                    .SetProperty(message => message.LeaseToken, leaseToken)
                    .SetProperty(message => message.LeaseExpiresAtUtc, leaseExpiresAtUtc),
                cancellationToken);
    }
}

