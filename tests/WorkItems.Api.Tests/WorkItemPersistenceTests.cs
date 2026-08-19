using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class WorkItemPersistenceTests
{
    [Fact]
    public async Task WorkItem_CanBeSavedLoadedAndTrackedThroughItsBehaviors()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var id = Guid.NewGuid();
        var dueAtUtc = factory.UtcNow.AddDays(1);
        var createdAtUtc = factory.UtcNow;
        var workItem = WorkItem.Create(
            id,
            "  驗證封裝後的模型  ",
            "High",
            dueAtUtc,
            createdAtUtc);

        database.WorkItems.Add(workItem);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var loadedWorkItem = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        Assert.Equal("驗證封裝後的模型", loadedWorkItem.Title);
        Assert.Equal(WorkItemKind.Standard, loadedWorkItem.Kind);
        Assert.Equal("High", loadedWorkItem.Priority);
        Assert.Equal("Open", loadedWorkItem.Status);
        Assert.Equal(dueAtUtc, loadedWorkItem.DueAtUtc);
        Assert.Null(loadedWorkItem.Assignee);
        Assert.Equal(createdAtUtc, loadedWorkItem.CreatedAtUtc);
        Assert.Equal(EntityState.Unchanged, database.Entry(loadedWorkItem).State);

        loadedWorkItem.AssignTo("  developer@example.test  ");
        var overdueStatusChanged = loadedWorkItem.MarkOverdue();

        Assert.True(overdueStatusChanged);
        Assert.Equal(EntityState.Modified, database.Entry(loadedWorkItem).State);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var overdueWorkItem = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        Assert.Equal("developer@example.test", overdueWorkItem.Assignee);
        Assert.Equal("Overdue", overdueWorkItem.Status);

        overdueWorkItem.Complete();

        Assert.Equal(EntityState.Modified, database.Entry(overdueWorkItem).State);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var completedStatus = await database.WorkItems
            .Where(candidate => candidate.Id == id)
            .Select(candidate => candidate.Status)
            .SingleAsync(cancellationToken);

        Assert.Equal("Completed", completedStatus);
    }

    [Fact]
    public async Task ApprovalWorkItem_CanBeSavedLoadedTrackedAndCompletedAfterAssignment()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var id = Guid.NewGuid();
        var approval = WorkItem.Create(
            id,
            "核准項目持久化",
            "Normal",
            factory.UtcNow.AddDays(1),
            factory.UtcNow,
            WorkItemKind.Approval);

        database.WorkItems.Add(approval);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var loadedApproval = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        Assert.Equal(WorkItemKind.Approval, loadedApproval.Kind);
        Assert.Equal("Open", loadedApproval.Status);
        Assert.Equal(EntityState.Unchanged, database.Entry(loadedApproval).State);

        var completedWithoutAssignee = loadedApproval.Complete();

        Assert.False(completedWithoutAssignee);
        Assert.Equal("Open", loadedApproval.Status);
        Assert.Equal(EntityState.Unchanged, database.Entry(loadedApproval).State);

        loadedApproval.AssignTo("approver@example.test");
        var completedAfterAssignment = loadedApproval.Complete();

        Assert.True(completedAfterAssignment);
        Assert.Equal("Completed", loadedApproval.Status);
        Assert.Equal(EntityState.Modified, database.Entry(loadedApproval).State);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var persistedApproval = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        Assert.Equal(WorkItemKind.Approval, persistedApproval.Kind);
        Assert.Equal("approver@example.test", persistedApproval.Assignee);
        Assert.Equal("Completed", persistedApproval.Status);
        Assert.Equal(EntityState.Unchanged, database.Entry(persistedApproval).State);
    }
}
