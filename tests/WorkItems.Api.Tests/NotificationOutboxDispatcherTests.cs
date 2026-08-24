using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationOutboxDispatcherTests
{
    [Fact]
    public async Task DispatchPendingAsync_EscalationFirstFailure_RetriesAtFiveMinuteBoundary()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount > 1));
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Escalation", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var failedSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromMilliseconds(1));
        var beforeBoundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMilliseconds(1));
        var boundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, failedSummary.NotificationFailureCount);
        Assert.Equal(0, beforeBoundarySummary.NotificationAttemptCount);
        Assert.Equal(1, boundarySummary.NotificationAttemptCount);
        Assert.Equal(2, providerAttemptCount);
    }

    [Fact]
    public async Task DispatchPendingAsync_EscalationSecondFailure_RetriesAtThirtyMinuteBoundary()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount > 2));
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Escalation", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var firstFailureSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(5));
        var secondFailureSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(30) - TimeSpan.FromMilliseconds(1));
        var beforeBoundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMilliseconds(1));
        var boundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, firstFailureSummary.NotificationFailureCount);
        Assert.Equal(1, secondFailureSummary.NotificationFailureCount);
        Assert.Equal(0, beforeBoundarySummary.NotificationAttemptCount);
        Assert.Equal(1, boundarySummary.NotificationAttemptCount);
        Assert.Equal(3, providerAttemptCount);
    }

    [Fact]
    public async Task DispatchPendingAsync_OverdueFirstFailure_RetriesAtFifteenMinuteBoundary()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount > 1));
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var failedSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(15) - TimeSpan.FromMilliseconds(1));
        var beforeBoundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMilliseconds(1));
        var boundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, failedSummary.NotificationFailureCount);
        Assert.Equal(0, beforeBoundarySummary.NotificationAttemptCount);
        Assert.Equal(1, boundarySummary.NotificationAttemptCount);
        Assert.Equal(2, providerAttemptCount);
    }

    [Fact]
    public async Task DispatchPendingAsync_OverdueSecondFailure_RetriesAtSixtyMinuteBoundary()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount > 2));
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var firstFailureSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(15));
        var secondFailureSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(60) - TimeSpan.FromMilliseconds(1));
        var beforeBoundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMilliseconds(1));
        var boundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, firstFailureSummary.NotificationFailureCount);
        Assert.Equal(1, secondFailureSummary.NotificationFailureCount);
        Assert.Equal(0, beforeBoundarySummary.NotificationAttemptCount);
        Assert.Equal(1, boundarySummary.NotificationAttemptCount);
        Assert.Equal(3, providerAttemptCount);
    }

    [Fact]
    public async Task DispatchPendingAsync_NewMessage_IsImmediatelyEligible()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var summary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal([workItem.Id], factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task DispatchPendingAsync_WhenCanceled_KeepsLeaseAndDoesNotScheduleOrdinaryFailureRetry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, token) =>
            {
                providerAttemptCount++;
                return providerAttemptCount == 1
                    ? Task.FromException<bool>(new OperationCanceledException(token))
                    : Task.FromResult(true);
            });
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => DispatchInNewScopeAsync(factory, cancellationToken));

        Assert.Equal(cancellationToken, exception.CancellationToken);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
            var pendingOutbox = await database.NotificationOutboxes
                .AsNoTracking()
                .SingleAsync(cancellationToken);
            Assert.Equal("Pending", pendingOutbox.Status);
            Assert.NotNull(pendingOutbox.LeaseToken);
            Assert.Equal(1, pendingOutbox.AttemptCount);
        }

        factory.Advance(TimeSpan.FromMinutes(1));
        var retrySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, retrySummary.NotificationAttemptCount);
        Assert.Equal(0, retrySummary.NotificationFailureCount);
        Assert.Equal(2, providerAttemptCount);
    }

    [Fact]
    public async Task DispatchPendingAsync_WhenCanceledBeforeProviderAccepts_RetriesAfterLeaseExpires()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerEntered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            idempotentNotificationHandler: async (_, _, token) =>
            {
                providerAttemptCount++;
                if (providerAttemptCount == 1)
                {
                    providerEntered.TrySetResult();
                    await Task.Delay(Timeout.InfiniteTimeSpan, token);
                }

                return true;
            });
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);
        using var cancellationSource = new CancellationTokenSource();

        var canceledDispatch = DispatchInNewScopeAsync(factory, cancellationSource.Token);
        await providerEntered.Task.WaitAsync(cancellationToken);
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => canceledDispatch);
        Assert.Equal(cancellationSource.Token, exception.CancellationToken);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
            var pendingOutbox = await database.NotificationOutboxes
                .AsNoTracking()
                .SingleAsync(cancellationToken);
            Assert.Equal("Pending", pendingOutbox.Status);
            Assert.NotNull(pendingOutbox.LeaseToken);
        }

        factory.Advance(TimeSpan.FromMinutes(2));
        var retrySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, retrySummary.NotificationAttemptCount);
        Assert.Equal(0, retrySummary.NotificationFailureCount);
        Assert.Equal(2, providerAttemptCount);
        Assert.Equal(
            [$"work-item:{workItem.Id}:status:Overdue", $"work-item:{workItem.Id}:status:Overdue"],
            factory.Notifications.AttemptedIdempotencyKeys);
    }

    [Fact]
    public async Task DispatchPendingAsync_WhenAcknowledgementIsLost_RetriesSameKeyWithoutDuplicateProviderEffect()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        var acceptedExternalEffects = new HashSet<string>(StringComparer.Ordinal);
        using var factory = new WorkItemsApiFactory(
            idempotentNotificationHandler: (_, idempotencyKey, _) =>
            {
                acceptedExternalEffects.Add(idempotencyKey);
                providerAttemptCount++;
                return providerAttemptCount == 1
                    ? Task.FromException<bool>(
                        new InvalidOperationException("Provider 已接受，但 ACK 遺失。"))
                    : Task.FromResult(true);
            });
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var firstSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(15));
        var secondSummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        var expectedIdempotencyKey = $"work-item:{workItem.Id}:status:Overdue";
        Assert.Equal(1, firstSummary.NotificationAttemptCount);
        Assert.Equal(1, firstSummary.NotificationFailureCount);
        Assert.Equal([workItem.Id], firstSummary.FailedNotificationWorkItemIds);
        Assert.Equal(1, secondSummary.NotificationAttemptCount);
        Assert.Equal(0, secondSummary.NotificationFailureCount);
        Assert.Equal(
            [expectedIdempotencyKey, expectedIdempotencyKey],
            factory.Notifications.AttemptedIdempotencyKeys);
        Assert.Equal([expectedIdempotencyKey], acceptedExternalEffects);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var sentOutbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Sent", sentOutbox.Status);
        Assert.Equal(2, sentOutbox.AttemptCount);
    }

    [Fact]
    public async Task DispatchPendingAsync_WhenProviderIsNotIdempotent_LostAcknowledgementCanDuplicateTheExternalEffect()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        var acceptedExternalEffectCount = 0;
        using var factory = new WorkItemsApiFactory(
            idempotentNotificationHandler: (_, _, _) =>
            {
                providerAttemptCount++;
                acceptedExternalEffectCount++;
                return providerAttemptCount == 1
                    ? Task.FromException<bool>(
                        new InvalidOperationException("Provider 已接受，但 ACK 遺失。"))
                    : Task.FromResult(true);
            });
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(15));
        await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(2, providerAttemptCount);
        Assert.Equal(2, acceptedExternalEffectCount);
        Assert.Equal(
            [$"work-item:{workItem.Id}:status:Overdue", $"work-item:{workItem.Id}:status:Overdue"],
            factory.Notifications.AttemptedIdempotencyKeys);
    }

    [Fact]
    public async Task DispatchPendingAsync_TwoDispatchersOnlyOneOwnsTheActiveLease()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerEntered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseProvider = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = new WorkItemsApiFactory(
            notificationHandler: async (_, token) =>
            {
                providerEntered.TrySetResult();
                await releaseProvider.Task.WaitAsync(token);
                return true;
            });
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var firstDispatch = DispatchInNewScopeAsync(factory, cancellationToken);
        await providerEntered.Task.WaitAsync(cancellationToken);

        var secondSummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
            var leasedOutbox = await database.NotificationOutboxes
                .AsNoTracking()
                .SingleAsync(cancellationToken);
            Assert.Equal("Pending", leasedOutbox.Status);
            Assert.NotNull(leasedOutbox.LeaseToken);
            Assert.True(leasedOutbox.LeaseExpiresAtUtc > factory.UtcNow);
        }

        releaseProvider.TrySetResult();
        var firstSummary = await firstDispatch;

        Assert.Equal(1, firstSummary.NotificationAttemptCount);
        Assert.Equal(0, secondSummary.NotificationAttemptCount);
        Assert.Single(factory.Notifications.AttemptedWorkItemIds);
    }

    private static WorkItem CreateOverdueWorkItem(DateTimeOffset utcNow)
    {
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "雙 Dispatcher 競爭",
            Priority = "Normal",
            DueAtUtc = utcNow.AddHours(-1),
            CreatedAtUtc = utcNow.AddDays(-1)
        };
        workItem.MarkOverdue();
        return workItem;
    }

    private static async Task SeedAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken,
        WorkItem workItem,
        NotificationOutbox outbox)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        database.WorkItems.Add(workItem);
        database.NotificationOutboxes.Add(outbox);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static async Task<NotificationDispatchSummary> DispatchInNewScopeAsync(
        WorkItemsApiFactory factory,
        CancellationToken cancellationToken)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider
            .GetRequiredService<INotificationOutboxDispatcher>();
        return await dispatcher.DispatchPendingAsync(cancellationToken);
    }
}
