using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

/// <summary>
/// 驗證 Day 32 重新排定到期時間需求的主流程事前 Oracle。
/// </summary>
public sealed class Day32RescheduleDueAtOracleTests
{
    [Fact]
    public async Task RescheduleDueAt_WhenOverdue_UpdatesDueAtAndReopensWithoutNotification()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(factory.UtcNow.AddHours(-2));
        workItem.MarkOverdue();
        var originalCreatedAtUtc = workItem.CreatedAtUtc;
        var originalConcurrencyToken = workItem.ConcurrencyToken;
        await SeedAsync(factory, cancellationToken, workItem);
        var newDueAtUtc = factory.UtcNow.AddDays(2);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = newDueAtUtc },
            cancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var persisted = await ReadAsync(factory, workItem.Id, cancellationToken);

        Assert.Equal(
            ["assignee", "createdAtUtc", "dueAtUtc", "id", "priority", "status", "title"],
            json.RootElement.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal("Open", json.RootElement.GetProperty("status").GetString());
        Assert.Equal(newDueAtUtc, json.RootElement.GetProperty("dueAtUtc").GetDateTimeOffset());
        Assert.Equal(newDueAtUtc, persisted.DueAtUtc);
        Assert.Equal("Open", persisted.Status);
        Assert.Equal(originalCreatedAtUtc, persisted.CreatedAtUtc);
        Assert.NotEqual(originalConcurrencyToken, persisted.ConcurrencyToken);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
        Assert.Equal(0, await CountOutboxAsync(factory, cancellationToken));
    }

    [Fact]
    public async Task RescheduleDueAt_WhenOpen_KeepsOpenStatus()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(factory.UtcNow.AddHours(1));
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = factory.UtcNow.AddHours(3) },
            cancellationToken);
        var persisted = await ReadAsync(factory, workItem.Id, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Open", persisted.Status);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task RescheduleDueAt_WhenDueAtEqualsNow_ReturnsValidationProblemWithoutChangingData()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(factory.UtcNow.AddHours(1));
        var originalDueAtUtc = workItem.DueAtUtc;
        var originalConcurrencyToken = workItem.ConcurrencyToken;
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = factory.UtcNow },
            cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var persisted = await ReadAsync(factory, workItem.Id, cancellationToken);

        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("DueAtUtc", out _));
        Assert.Equal(originalDueAtUtc, persisted.DueAtUtc);
        Assert.Equal(originalConcurrencyToken, persisted.ConcurrencyToken);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task RescheduleDueAt_WhenCompleted_ReturnsConflictWithoutChangingData()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = CreateWorkItem(factory.UtcNow.AddHours(1));
        workItem.Complete();
        var originalDueAtUtc = workItem.DueAtUtc;
        var originalConcurrencyToken = workItem.ConcurrencyToken;
        await SeedAsync(factory, cancellationToken, workItem);

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{workItem.Id}/due-at",
            new { dueAtUtc = factory.UtcNow.AddDays(1) },
            cancellationToken);
        var persisted = await ReadAsync(factory, workItem.Id, cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Completed", persisted.Status);
        Assert.Equal(originalDueAtUtc, persisted.DueAtUtc);
        Assert.Equal(originalConcurrencyToken, persisted.ConcurrencyToken);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task RescheduleDueAt_WhenMissing_ReturnsNotFound()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PutAsJsonAsync(
            $"/api/work-items/{Guid.NewGuid()}/due-at",
            new { dueAtUtc = factory.UtcNow.AddDays(1) },
            cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(factory.Notifications.AttemptedWorkItemIds);
        Assert.Equal(0, await CountOutboxAsync(factory, cancellationToken));
    }

    private static WorkItem CreateWorkItem(DateTimeOffset dueAtUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = "Day 32 重新排定測試",
            Priority = "Normal",
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };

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

    private static async Task<WorkItem> ReadAsync(
        WorkItemsApiFactory factory,
        Guid id,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.WorkItems
            .AsNoTracking()
            .SingleAsync(workItem => workItem.Id == id, cancellationToken);
    }

    private static async Task<int> CountOutboxAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.NotificationOutboxes.CountAsync(cancellationToken);
    }
}
