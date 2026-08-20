using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class WorkItemsSqliteSchemaTests
{
    [Fact]
    public async Task WorkItemsDatabase_WhenCreated_PreservesSqliteSchema()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();

        var columns = await ReadWorkItemsColumnsAsync(database, cancellationToken);

        Assert.Equal(
            [
                new SqliteColumn("Assignee", "TEXT", IsRequired: false, IsPrimaryKey: false),
                new SqliteColumn("CreatedAtUtc", "INTEGER", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("DueAtUtc", "INTEGER", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("Id", "TEXT", IsRequired: true, IsPrimaryKey: true),
                new SqliteColumn("Priority", "TEXT", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("Status", "TEXT", IsRequired: true, IsPrimaryKey: false),
                new SqliteColumn("Title", "TEXT", IsRequired: true, IsPrimaryKey: false)
            ],
            columns);
    }

    private static async Task<SqliteColumn[]> ReadWorkItemsColumnsAsync(
        WorkItemsDbContext database,
        CancellationToken cancellationToken)
    {
        await database.Database.OpenConnectionAsync(cancellationToken);
        await using var command = database.Database.GetDbConnection().CreateCommand();
        command.CommandText = "PRAGMA table_info('WorkItems');";

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = new List<SqliteColumn>();
        while (await reader.ReadAsync(cancellationToken))
        {
            columns.Add(
                new SqliteColumn(
                    reader.GetString(1),
                    reader.GetString(2),
                    IsRequired: reader.GetInt64(3) == 1,
                    IsPrimaryKey: reader.GetInt64(5) == 1));
        }

        return columns.OrderBy(column => column.Name, StringComparer.Ordinal).ToArray();
    }

    private sealed record SqliteColumn(
        string Name,
        string StorageType,
        bool IsRequired,
        bool IsPrimaryKey);
}
