using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.NotificationDelivery;
using Xunit;

namespace WorkItems.Api.Tests;

/// <summary>
/// 由主流程固定、同時套用到兩份候選的 Day 27 外部行為驗證。
/// </summary>
public sealed class Day27HostOracleTests
{
    [Fact]
    public async Task EnabledExhaustion_WhenProviderRejectsAtLimit_StopsFutureAttempts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var baseFactory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
            {
                providerAttemptCount++;
                return Task.FromResult(false);
            });
        using var factory = ConfigureRetry(baseFactory, enableExhaustion: true, maximumAttempts: 1);
        var outboxId = await SeedPendingOutboxAsync(factory, baseFactory.UtcNow, cancellationToken);

        var firstSummary = await DispatchAsync(factory, cancellationToken);
        var secondSummary = await DispatchAsync(factory, cancellationToken);

        Assert.Equal(1, firstSummary.NotificationAttemptCount);
        Assert.Equal(1, firstSummary.NotificationFailureCount);
        Assert.Equal(0, secondSummary.NotificationAttemptCount);
        Assert.Equal(1, providerAttemptCount);

        var persisted = await LoadOutboxAsync(factory, outboxId, cancellationToken);
        Assert.Equal("Exhausted", persisted.Status);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Null(persisted.LeaseToken);
        Assert.Null(persisted.LeaseExpiresAtUtc);
    }

    [Fact]
    public async Task EnabledExhaustion_WhenProviderAcknowledgesAtLimit_MarksSent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var baseFactory = new WorkItemsApiFactory();
        using var factory = ConfigureRetry(baseFactory, enableExhaustion: true, maximumAttempts: 1);
        var outboxId = await SeedPendingOutboxAsync(factory, baseFactory.UtcNow, cancellationToken);

        var summary = await DispatchAsync(factory, cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(0, summary.NotificationFailureCount);
        var persisted = await LoadOutboxAsync(factory, outboxId, cancellationToken);
        Assert.Equal("Sent", persisted.Status);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Equal(baseFactory.UtcNow, persisted.SentAtUtc);
    }

    [Fact]
    public async Task DisabledExhaustion_WhenProviderRejectsAtLimit_KeepsPendingRetry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var baseFactory = new WorkItemsApiFactory(
            notificationHandler: (_, _) => Task.FromResult(false));
        using var factory = ConfigureRetry(baseFactory, enableExhaustion: false, maximumAttempts: 1);
        var outboxId = await SeedPendingOutboxAsync(factory, baseFactory.UtcNow, cancellationToken);

        var summary = await DispatchAsync(factory, cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);
        var persisted = await LoadOutboxAsync(factory, outboxId, cancellationToken);
        Assert.Equal("Pending", persisted.Status);
        Assert.Equal(1, persisted.AttemptCount);
        Assert.Null(persisted.LeaseToken);
        Assert.Null(persisted.LeaseExpiresAtUtc);
    }

    private static WebApplicationFactory<Program> ConfigureRetry(
        WorkItemsApiFactory factory,
        bool enableExhaustion,
        int maximumAttempts) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["NotificationRetry:EnableExhaustion"] =
                            enableExhaustion.ToString(),
                        ["NotificationRetry:MaximumAttempts"] =
                            maximumAttempts.ToString(
                                System.Globalization.CultureInfo.InvariantCulture)
                    });
            });
        });

    private static async Task<Guid> SeedPendingOutboxAsync(
        WebApplicationFactory<Program> factory,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "主流程固定 Oracle",
            Priority = "Normal",
            DueAtUtc = utcNow.AddHours(-1),
            CreatedAtUtc = utcNow.AddDays(-1)
        };
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", utcNow);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        database.NotificationOutboxes.Add(outbox);
        await database.SaveChangesAsync(cancellationToken);
        return outbox.Id;
    }

    private static async Task<NotificationDispatchSummary> DispatchAsync(
        WebApplicationFactory<Program> factory,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider
            .GetRequiredService<INotificationOutboxDispatcher>();
        return await dispatcher.DispatchPendingAsync(cancellationToken);
    }

    private static async Task<NotificationOutbox> LoadOutboxAsync(
        WebApplicationFactory<Program> factory,
        Guid outboxId,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        return await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(outbox => outbox.Id == outboxId, cancellationToken);
    }
}
