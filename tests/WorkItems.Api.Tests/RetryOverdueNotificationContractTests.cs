using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class RetryOverdueNotificationContractTests
{
    [Fact]
    public async Task RetryOverdueNotification_WhenWorkItemDoesNotExist_ReturnsNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/work-items/{Guid.NewGuid()}/overdue-notification/retry",
            content: null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task RetryOverdueNotification_WhenWorkItemIsNotOverdue_ReturnsConflictProblem()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await CreateWorkItemAsync(factory, isOverdue: false, cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification/retry",
            content: null,
            cancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status409Conflict, problem.Status);
        Assert.Equal("工作項目狀態不允許重送逾期通知。", problem.Title);
        Assert.Equal("只有 Overdue 狀態的工作項目可以重送逾期通知。", problem.Detail);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task RetryOverdueNotification_WhenAcceptedRequestIsRepeated_ReschedulesSameDurableIntentWithoutCallingProvider()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await CreateWorkItemAsync(factory, isOverdue: true, cancellationToken);
        var outbox = NotificationOutbox.Create(
            workItem.Id,
            "Overdue",
            factory.UtcNow.AddHours(1));
        await SeedOutboxAsync(factory, outbox, cancellationToken);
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
        Assert.Empty(factory.Notifications.EscalatedWorkItemIds);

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
        Assert.True(persistedOutbox.NextAttemptAtUtc <= factory.UtcNow);

        using var dispatchResponse = await client.PostAsync(
            "/api/work-items/process-overdue",
            content: null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, dispatchResponse.StatusCode);
        Assert.Equal([workItem.Id], factory.Notifications.AttemptedWorkItemIds);
        Assert.Equal([outbox.IdempotencyKey], factory.Notifications.AttemptedIdempotencyKeys);
    }

    [Fact]
    public async Task RetryOverdueNotification_WhenNoPendingIntentExists_ReturnsConflictWithoutCallingProvider()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await CreateWorkItemAsync(factory, isOverdue: true, cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification/retry",
            content: null,
            cancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal("找不到可重試的逾期通知。", problem.Title);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    private static async Task<WorkItem> CreateWorkItemAsync(
        WorkItemsApiFactory factory,
        bool isOverdue,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "人工重送逾期通知",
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

    private static async Task SeedOutboxAsync(
        WorkItemsApiFactory factory,
        NotificationOutbox outbox,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.NotificationOutboxes.Add(outbox);
        await database.SaveChangesAsync(cancellationToken);
    }
}
