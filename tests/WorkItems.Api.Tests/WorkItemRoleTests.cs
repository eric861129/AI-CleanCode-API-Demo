using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class WorkItemRoleTests
{
    [Fact]
    public void Status_CannotBeSetThroughPublicInterface()
    {
        var statusProperty = Assert.IsAssignableFrom<PropertyInfo>(
            typeof(WorkItem).GetProperty(nameof(WorkItem.Status)));
        var statusSetter = Assert.IsAssignableFrom<MethodInfo>(statusProperty.SetMethod);

        Assert.False(statusSetter.IsPublic);
    }

    [Fact]
    public void Assignee_CannotBeSetThroughPublicInterface()
    {
        var assigneeProperty = Assert.IsAssignableFrom<PropertyInfo>(
            typeof(WorkItem).GetProperty(nameof(WorkItem.Assignee)));
        var assigneeSetter = Assert.IsAssignableFrom<MethodInfo>(assigneeProperty.SetMethod);

        Assert.False(assigneeSetter.IsPublic);
    }

    [Fact]
    public void DueAtUtc_CannotBeSetThroughPublicInterface()
    {
        var dueAtUtcProperty = Assert.IsAssignableFrom<PropertyInfo>(
            typeof(WorkItem).GetProperty(nameof(WorkItem.DueAtUtc)));
        var dueAtUtcSetter = Assert.IsAssignableFrom<MethodInfo>(dueAtUtcProperty.SetMethod);

        Assert.False(dueAtUtcSetter.IsPublic);
    }

    [Fact]
    public async Task RestrictedState_CanBeStoredLoadedAndTrackedByEfCore()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "驗證持久化角色",
            Priority = "High",
            CreatedAtUtc = factory.UtcNow
        };
        workItem.AssignTo("  owner@example.test  ");
        workItem.Reschedule(factory.UtcNow.AddDays(1));

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);

        Assert.Equal(EntityState.Unchanged, database.Entry(workItem).State);

        database.ChangeTracker.Clear();
        var loadedWorkItem = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == workItem.Id,
            cancellationToken);

        Assert.Equal("Open", loadedWorkItem.Status);
        Assert.Equal("owner@example.test", loadedWorkItem.Assignee);
        Assert.Equal(EntityState.Unchanged, database.Entry(loadedWorkItem).State);

        loadedWorkItem.Complete();

        Assert.Equal(EntityState.Modified, database.Entry(loadedWorkItem).State);

        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();
        var persistedStatus = await database.WorkItems
            .Where(candidate => candidate.Id == workItem.Id)
            .Select(candidate => candidate.Status)
            .SingleAsync(cancellationToken);

        Assert.Equal("Completed", persistedStatus);
    }

    [Fact]
    public async Task RescheduledDueAt_CanBeStoredLoadedAndTrackedByEfCore()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        var originalDueAtUtc = factory.UtcNow.AddDays(1);
        var rescheduledDueAtUtc = factory.UtcNow.AddDays(3);
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "驗證重新排定持久化",
            Priority = "Normal",
            CreatedAtUtc = factory.UtcNow
        };
        workItem.Reschedule(originalDueAtUtc);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var loadedWorkItem = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == workItem.Id,
            cancellationToken);

        Assert.Equal(originalDueAtUtc, loadedWorkItem.DueAtUtc);
        Assert.Equal(EntityState.Unchanged, database.Entry(loadedWorkItem).State);

        loadedWorkItem.Reschedule(rescheduledDueAtUtc);

        Assert.Equal(EntityState.Modified, database.Entry(loadedWorkItem).State);

        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();
        var persistedDueAtUtc = await database.WorkItems
            .Where(candidate => candidate.Id == workItem.Id)
            .Select(candidate => candidate.DueAtUtc)
            .SingleAsync(cancellationToken);

        Assert.Equal(rescheduledDueAtUtc, persistedDueAtUtc);
    }
}
