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
    public async Task RetryOverdueNotification_WhenWorkItemIsOverdue_AttemptsOneRegularNotificationAndReturnsAccepted()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = await CreateWorkItemAsync(factory, isOverdue: true, cancellationToken);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            $"/api/work-items/{workItem.Id}/overdue-notification/retry",
            content: null,
            cancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal([workItem.Id], factory.Notifications.OverdueWorkItemIds);
        Assert.Empty(factory.Notifications.EscalatedWorkItemIds);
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
}
