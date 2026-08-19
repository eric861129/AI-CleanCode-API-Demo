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
        var rescheduledDueAtUtc = factory.UtcNow.AddDays(5);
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
        Assert.Equal("High", loadedWorkItem.Priority);
        Assert.Equal("Open", loadedWorkItem.Status);
        Assert.Equal(dueAtUtc, loadedWorkItem.DueAtUtc);
        Assert.Null(loadedWorkItem.Assignee);
        Assert.Equal(createdAtUtc, loadedWorkItem.CreatedAtUtc);
        Assert.Equal(EntityState.Unchanged, database.Entry(loadedWorkItem).State);

        loadedWorkItem.AssignTo("  developer@example.test  ");
        var overdueStatusChanged = loadedWorkItem.MarkOverdue();
        loadedWorkItem.Reschedule(rescheduledDueAtUtc);

        Assert.True(overdueStatusChanged);
        Assert.Equal(EntityState.Modified, database.Entry(loadedWorkItem).State);
        Assert.True(database.Entry(loadedWorkItem).Property(item => item.DueAtUtc).IsModified);
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();

        var overdueWorkItem = await database.WorkItems.SingleAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        Assert.Equal("developer@example.test", overdueWorkItem.Assignee);
        Assert.Equal("Overdue", overdueWorkItem.Status);
        Assert.Equal(rescheduledDueAtUtc, overdueWorkItem.DueAtUtc);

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
}
