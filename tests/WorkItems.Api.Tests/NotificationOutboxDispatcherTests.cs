using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkItems.Api.Data;
using WorkItems.Api.Models;
using WorkItems.Api.UseCases.NotificationDelivery;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationOutboxDispatcherTests
{
    [Fact]
    public void CompositionRoot_WhenExhaustionIsEnabledWithZeroAttempts_RejectsConfiguration()
    {
        using var factory = new WorkItemsApiFactory(
            enableNotificationExhaustion: true,
            maximumNotificationAttempts: 0);

        var exception = Assert.Throws<OptionsValidationException>(
            () => factory.CreateClient());

        Assert.Contains(
            "啟用通知重試耗盡時，最大嘗試次數必須大於零。",
            exception.Failures);
    }

    [Fact]
    public async Task DispatchPendingAsync_ExhaustionDisabled_RetriesBeyondMaximumAttempts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
            {
                providerAttemptCount++;
                return Task.FromResult(false);
            },
            enableNotificationExhaustion: false,
            maximumNotificationAttempts: 1);
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(15));
        var secondSummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, secondSummary.NotificationAttemptCount);
        Assert.Equal(1, secondSummary.NotificationFailureCount);
        Assert.Equal(2, providerAttemptCount);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var pendingOutbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Pending", pendingOutbox.Status);
        Assert.Equal(2, pendingOutbox.AttemptCount);
        Assert.Null(pendingOutbox.LeaseToken);
        Assert.Equal(factory.UtcNow.AddMinutes(60), pendingOutbox.NextAttemptAtUtc);
    }

    [Fact]
    public async Task DispatchPendingAsync_FailureBeforeMaximumAttempts_SchedulesRetry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) => Task.FromResult(false),
            enableNotificationExhaustion: true,
            maximumNotificationAttempts: 2);
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var summary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var pendingOutbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Pending", pendingOutbox.Status);
        Assert.Equal(1, pendingOutbox.AttemptCount);
        Assert.Null(pendingOutbox.LeaseToken);
        Assert.Equal(factory.UtcNow.AddMinutes(15), pendingOutbox.NextAttemptAtUtc);
    }

    [Fact]
    public async Task DispatchPendingAsync_FailureAtMaximumAttempts_ExhaustsAndSkipsLaterScans()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
            {
                providerAttemptCount++;
                return Task.FromResult(false);
            },
            enableNotificationExhaustion: true,
            maximumNotificationAttempts: 1);
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var exhaustedSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromDays(1));
        var laterSummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, exhaustedSummary.NotificationAttemptCount);
        Assert.Equal(1, exhaustedSummary.NotificationFailureCount);
        Assert.Equal(0, laterSummary.NotificationAttemptCount);
        Assert.Equal(1, providerAttemptCount);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var exhaustedOutbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Exhausted", exhaustedOutbox.Status);
        Assert.Equal(1, exhaustedOutbox.AttemptCount);
        Assert.Null(exhaustedOutbox.LeaseToken);
        Assert.Null(exhaustedOutbox.LeaseExpiresAtUtc);
        Assert.Equal(outbox.NextAttemptAtUtc, exhaustedOutbox.NextAttemptAtUtc);
        Assert.Null(exhaustedOutbox.SentAtUtc);
    }

    [Fact]
    public async Task DispatchPendingAsync_SuccessAtMaximumAttempts_MarksSent()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount == 2),
            enableNotificationExhaustion: true,
            maximumNotificationAttempts: 2);
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(TimeSpan.FromMinutes(15));
        var successSummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, successSummary.NotificationAttemptCount);
        Assert.Equal(0, successSummary.NotificationFailureCount);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var sentOutbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Sent", sentOutbox.Status);
        Assert.Equal(2, sentOutbox.AttemptCount);
        Assert.Null(sentOutbox.LeaseToken);
        Assert.NotNull(sentOutbox.SentAtUtc);
    }

    [Fact]
    public async Task DispatchPendingAsync_ProviderExceptionAtMaximumAttempts_Exhausts()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) => Task.FromException<bool>(
                new InvalidOperationException("通知供應商失敗。")),
            enableNotificationExhaustion: true,
            maximumNotificationAttempts: 1);
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(workItem.Id, "Overdue", factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var summary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(1, summary.NotificationFailureCount);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<WorkItemsDbContext>();
        var exhaustedOutbox = await database.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Exhausted", exhaustedOutbox.Status);
        Assert.Equal(1, exhaustedOutbox.AttemptCount);
        Assert.Null(exhaustedOutbox.LeaseToken);
        Assert.Null(exhaustedOutbox.LeaseExpiresAtUtc);
    }

    [Fact]
    public async Task DispatchPendingAsync_EscalationFirstFailure_RetriesAtFiveMinuteBoundary()
    {
        await AssertFirstFailureRetryBoundaryAsync(
            "Escalation",
            TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task DispatchPendingAsync_EscalationSecondFailure_RetriesAtThirtyMinuteBoundary()
    {
        await AssertSecondFailureRetryBoundaryAsync(
            "Escalation",
            TimeSpan.FromMinutes(5),
            TimeSpan.FromMinutes(30));
    }

    [Fact]
    public async Task DispatchPendingAsync_OverdueFirstFailure_RetriesAtFifteenMinuteBoundary()
    {
        await AssertFirstFailureRetryBoundaryAsync(
            "Overdue",
            TimeSpan.FromMinutes(15));
    }

    [Fact]
    public async Task DispatchPendingAsync_OverdueSecondFailure_RetriesAtSixtyMinuteBoundary()
    {
        await AssertSecondFailureRetryBoundaryAsync(
            "Overdue",
            TimeSpan.FromMinutes(15),
            TimeSpan.FromMinutes(60));
    }

    [Fact]
    public async Task DispatchPendingAsync_NewMessage_IsImmediatelyEligible()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new WorkItemsApiFactory();
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(
            workItem.Id,
            "Overdue",
            factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var summary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, summary.NotificationAttemptCount);
        Assert.Equal(0, summary.NotificationFailureCount);
        Assert.Single(factory.Notifications.AttemptedWorkItemIds);
    }

    [Fact]
    public async Task DispatchPendingAsync_WhenCanceled_KeepsLeaseAndDoesNotScheduleOrdinaryRetry()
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
            },
            enableNotificationExhaustion: true,
            maximumNotificationAttempts: 1);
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
            Assert.Equal(outbox.NextAttemptAtUtc, pendingOutbox.NextAttemptAtUtc);
        }

        factory.Advance(TimeSpan.FromMinutes(2));
        var retrySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, retrySummary.NotificationAttemptCount);
        Assert.Equal(0, retrySummary.NotificationFailureCount);
        Assert.Equal(2, providerAttemptCount);
        Assert.Equal(
            [$"work-item:{workItem.Id}:status:Overdue", $"work-item:{workItem.Id}:status:Overdue"],
            factory.Notifications.AttemptedIdempotencyKeys);

        await using var completedScope = factory.Services.CreateAsyncScope();
        var completedDatabase = completedScope.ServiceProvider
            .GetRequiredService<WorkItemsDbContext>();
        var sentOutbox = await completedDatabase.NotificationOutboxes
            .AsNoTracking()
            .SingleAsync(cancellationToken);
        Assert.Equal("Sent", sentOutbox.Status);
        Assert.Equal(2, sentOutbox.AttemptCount);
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

    private static async Task AssertFirstFailureRetryBoundaryAsync(
        string notificationKind,
        TimeSpan retryDelay)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount > 1));
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(
            workItem.Id,
            notificationKind,
            factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var failedSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(retryDelay - TimeSpan.FromMilliseconds(1));
        var beforeBoundarySummary = await DispatchInNewScopeAsync(
            factory,
            cancellationToken);
        factory.Advance(TimeSpan.FromMilliseconds(1));
        var boundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, failedSummary.NotificationAttemptCount);
        Assert.Equal(1, failedSummary.NotificationFailureCount);
        Assert.Equal(0, beforeBoundarySummary.NotificationAttemptCount);
        Assert.Equal(1, boundarySummary.NotificationAttemptCount);
        Assert.Equal(0, boundarySummary.NotificationFailureCount);
        Assert.Equal(2, providerAttemptCount);
    }

    private static async Task AssertSecondFailureRetryBoundaryAsync(
        string notificationKind,
        TimeSpan firstRetryDelay,
        TimeSpan secondRetryDelay)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var providerAttemptCount = 0;
        using var factory = new WorkItemsApiFactory(
            notificationHandler: (_, _) =>
                Task.FromResult(++providerAttemptCount > 2));
        var workItem = CreateOverdueWorkItem(factory.UtcNow);
        var outbox = NotificationOutbox.Create(
            workItem.Id,
            notificationKind,
            factory.UtcNow);
        await SeedAsync(factory, cancellationToken, workItem, outbox);

        var firstFailureSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(firstRetryDelay);
        var secondFailureSummary = await DispatchInNewScopeAsync(factory, cancellationToken);
        factory.Advance(secondRetryDelay - TimeSpan.FromMilliseconds(1));
        var beforeBoundarySummary = await DispatchInNewScopeAsync(
            factory,
            cancellationToken);
        factory.Advance(TimeSpan.FromMilliseconds(1));
        var boundarySummary = await DispatchInNewScopeAsync(factory, cancellationToken);

        Assert.Equal(1, firstFailureSummary.NotificationAttemptCount);
        Assert.Equal(1, firstFailureSummary.NotificationFailureCount);
        Assert.Equal(1, secondFailureSummary.NotificationAttemptCount);
        Assert.Equal(1, secondFailureSummary.NotificationFailureCount);
        Assert.Equal(0, beforeBoundarySummary.NotificationAttemptCount);
        Assert.Equal(1, boundarySummary.NotificationAttemptCount);
        Assert.Equal(0, boundarySummary.NotificationFailureCount);
        Assert.Equal(3, providerAttemptCount);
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
