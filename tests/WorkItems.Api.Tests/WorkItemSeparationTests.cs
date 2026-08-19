using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WorkItems.Api.Data;
using WorkItems.Api.Mappings;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class WorkItemSeparationTests
{
    [Fact]
    public void Mapping_RoundTripsAllDomainDataThroughPersistenceModel()
    {
        var id = Guid.Parse("5632772d-f20f-4c73-8998-50ce23ada257");
        var dueAtUtc = new DateTimeOffset(2026, 9, 3, 8, 30, 0, TimeSpan.Zero);
        var createdAtUtc = new DateTimeOffset(2026, 9, 1, 7, 15, 0, TimeSpan.Zero);
        var persistenceModel = new WorkItemEntity
        {
            Id = id,
            Title = "驗證完整分離",
            Priority = "High",
            Status = "Overdue",
            DueAtUtc = dueAtUtc,
            Assignee = "developer@example.test",
            CreatedAtUtc = createdAtUtc
        };

        var restored = persistenceModel
            .ToDomainObject()
            .ToPersistenceModel()
            .ToDomainObject();

        Assert.Equal(id, restored.Id);
        Assert.Equal("驗證完整分離", restored.Title);
        Assert.Equal("High", restored.Priority);
        Assert.Equal("Overdue", restored.Status);
        Assert.Equal(dueAtUtc, restored.DueAtUtc);
        Assert.Equal("developer@example.test", restored.Assignee);
        Assert.Equal(createdAtUtc, restored.CreatedAtUtc);
    }

    [Fact]
    public void Mapping_SynchronizesDomainChangesToTrackedPersistenceModel()
    {
        var persistenceModel = CreatePersistenceModel();
        var workItem = persistenceModel.ToDomainObject();
        workItem.Assign("owner@example.test");
        workItem.Complete();

        workItem.ApplyTo(persistenceModel);

        Assert.Equal("owner@example.test", persistenceModel.Assignee);
        Assert.Equal("Completed", persistenceModel.Status);
    }

    [Fact]
    public async Task PersistenceModel_RoundTripsThroughSqliteWithStableSchema()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(
            Path.GetTempPath(),
            $"day-10-full-separation-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath};Pooling=False";

        try
        {
            await using (var database = CreateDatabase(connectionString))
            {
                await database.Database.EnsureCreatedAsync(cancellationToken);
                database.WorkItems.Add(CreatePersistenceModel());
                await database.SaveChangesAsync(cancellationToken);
            }

            await using (var database = CreateDatabase(connectionString))
            {
                var stored = await database.WorkItems
                    .AsNoTracking()
                    .SingleAsync(cancellationToken);

                Assert.Equal(Guid.Parse("5632772d-f20f-4c73-8998-50ce23ada257"), stored.Id);
                Assert.Equal("驗證完整分離", stored.Title);
                Assert.Equal("High", stored.Priority);
                Assert.Equal("Open", stored.Status);
                Assert.Equal(
                    new DateTimeOffset(2026, 9, 3, 8, 30, 0, TimeSpan.Zero),
                    stored.DueAtUtc);
                Assert.Equal("developer@example.test", stored.Assignee);
                Assert.Equal(
                    new DateTimeOffset(2026, 9, 1, 7, 15, 0, TimeSpan.Zero),
                    stored.CreatedAtUtc);
            }

            var columns = await ReadColumnsAsync(connectionString, cancellationToken);
            Assert.Equal(
                new Dictionary<string, string>
                {
                    ["Id"] = "TEXT",
                    ["Title"] = "TEXT",
                    ["Priority"] = "TEXT",
                    ["Status"] = "TEXT",
                    ["DueAtUtc"] = "INTEGER",
                    ["Assignee"] = "TEXT",
                    ["CreatedAtUtc"] = "INTEGER"
                },
                columns);
        }
        finally
        {
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [Fact]
    public async Task Reschedule_TracksAndPersistsOnlyDueAtUtcThroughSqlite()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databasePath = Path.Combine(
            Path.GetTempPath(),
            $"day-10-reschedule-{Guid.NewGuid():N}.db");
        var connectionString = $"Data Source={databasePath};Pooling=False";
        var rescheduledDueAtUtc = new DateTimeOffset(2026, 9, 8, 10, 45, 0, TimeSpan.Zero);

        try
        {
            await using (var database = CreateDatabase(connectionString))
            {
                await database.Database.EnsureCreatedAsync(cancellationToken);
                database.WorkItems.Add(CreatePersistenceModel());
                await database.SaveChangesAsync(cancellationToken);
            }

            await using (var database = CreateDatabase(connectionString))
            {
                var persistenceModel = await database.WorkItems.SingleAsync(cancellationToken);
                var workItem = persistenceModel.ToDomainObject();

                workItem.Reschedule(rescheduledDueAtUtc);
                workItem.ApplyTo(persistenceModel);

                var entry = database.Entry(persistenceModel);
                Assert.Equal(EntityState.Modified, entry.State);
                Assert.Equal(
                    [nameof(WorkItemEntity.DueAtUtc)],
                    entry.Properties
                        .Where(property => property.IsModified)
                        .Select(property => property.Metadata.Name)
                        .ToArray());

                await database.SaveChangesAsync(cancellationToken);
                Assert.Equal(EntityState.Unchanged, entry.State);
            }

            await using (var database = CreateDatabase(connectionString))
            {
                var stored = await database.WorkItems
                    .AsNoTracking()
                    .SingleAsync(cancellationToken);

                Assert.Equal(rescheduledDueAtUtc, stored.DueAtUtc);
                Assert.Equal("驗證完整分離", stored.Title);
                Assert.Equal("High", stored.Priority);
                Assert.Equal("Open", stored.Status);
                Assert.Equal("developer@example.test", stored.Assignee);
                Assert.Equal(
                    new DateTimeOffset(2026, 9, 1, 7, 15, 0, TimeSpan.Zero),
                    stored.CreatedAtUtc);
            }
        }
        finally
        {
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    private static WorkItemEntity CreatePersistenceModel() =>
        new()
        {
            Id = Guid.Parse("5632772d-f20f-4c73-8998-50ce23ada257"),
            Title = "驗證完整分離",
            Priority = "High",
            Status = "Open",
            DueAtUtc = new DateTimeOffset(2026, 9, 3, 8, 30, 0, TimeSpan.Zero),
            Assignee = "developer@example.test",
            CreatedAtUtc = new DateTimeOffset(2026, 9, 1, 7, 15, 0, TimeSpan.Zero)
        };

    private static WorkItemsDbContext CreateDatabase(string connectionString)
    {
        var options = new DbContextOptionsBuilder<WorkItemsDbContext>()
            .UseSqlite(connectionString)
            .Options;
        return new WorkItemsDbContext(options);
    }

    private static async Task<Dictionary<string, string>> ReadColumnsAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info('WorkItems');";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var columns = new Dictionary<string, string>();

        while (await reader.ReadAsync(cancellationToken))
        {
            columns.Add(reader.GetString(1), reader.GetString(2));
        }

        return columns;
    }
}
