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
            DueAtUtc = factory.UtcNow.AddDays(1),
            CreatedAtUtc = factory.UtcNow
        };
        workItem.AssignTo("  owner@example.test  ");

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
    public async Task SqliteSchema_PreservesWorkItemColumnsAndUnixMillisecondStorageTypes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();

        var columns = await ReadWorkItemsTableColumnsAsync(factory, cancellationToken);

        Assert.Equal(
            [
                new SqliteColumn("Id", "TEXT", IsRequired: true, IsPrimaryKey: true),
                new SqliteColumn("Title", "TEXT", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("Priority", "TEXT", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("Status", "TEXT", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("DueAtUtc", "INTEGER", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("Assignee", "TEXT", IsRequired: false, IsPrimaryKey: false),
                new SqliteColumn("CreatedAtUtc", "INTEGER", IsRequired: true, IsPrimaryKey: false)
            ],
            columns);
    }

    private static async Task<IReadOnlyList<SqliteColumn>> ReadWorkItemsTableColumnsAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var connection = database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info('WorkItems');";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = new List<SqliteColumn>();

        while (await reader.ReadAsync(cancellationToken))
        {
            columns.Add(new SqliteColumn(
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt64(3) == 1,
                reader.GetInt64(5) == 1));
        }

        return columns;
    }

    private sealed record SqliteColumn(
        string Name,
        string StorageType,
        bool IsRequired,
        bool IsPrimaryKey);
}
