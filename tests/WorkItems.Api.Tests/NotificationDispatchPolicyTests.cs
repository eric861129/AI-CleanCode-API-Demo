using WorkItems.Api.UseCases.NotificationDelivery;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationDispatchPolicyTests
{
    private static readonly DateTimeOffset ClaimUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CalculateLeaseExpiration_ReturnsOneMinuteAfterClaimTime()
    {
        var policy = new NotificationDispatchPolicy();

        var leaseExpiration = policy.CalculateLeaseExpiration(ClaimUtc);

        Assert.Equal(ClaimUtc.AddMinutes(1), leaseExpiration);
    }

    [Theory]
    [InlineData("Escalation", NotificationDeliveryRoute.Escalation)]
    [InlineData("Overdue", NotificationDeliveryRoute.Overdue)]
    [InlineData("escalation", NotificationDeliveryRoute.Overdue)]
    [InlineData("Unknown", NotificationDeliveryRoute.Overdue)]
    public void SelectDeliveryRoute_PreservesExistingNotificationKindRouting(
        string notificationKind,
        NotificationDeliveryRoute expectedRoute)
    {
        var policy = new NotificationDispatchPolicy();

        var route = policy.SelectDeliveryRoute(notificationKind);

        Assert.Equal(expectedRoute, route);
    }

    [Theory]
    [InlineData(true, true, 3, 3, NotificationDispatchCompletion.MarkSent)]
    [InlineData(false, false, 3, 3, NotificationDispatchCompletion.ScheduleRetry)]
    [InlineData(false, true, 2, 3, NotificationDispatchCompletion.ScheduleRetry)]
    [InlineData(false, true, 3, 3, NotificationDispatchCompletion.MarkExhausted)]
    [InlineData(false, true, 4, 3, NotificationDispatchCompletion.MarkExhausted)]
    public void DecideCompletion_ReturnsActionForAcknowledgementAndRetryLimit(
        bool acknowledged,
        bool enableExhaustion,
        int attemptCount,
        int maximumAttempts,
        NotificationDispatchCompletion expectedCompletion)
    {
        var policy = new NotificationDispatchPolicy();

        var completion = policy.DecideCompletion(
            acknowledged,
            enableExhaustion,
            attemptCount,
            maximumAttempts);

        Assert.Equal(expectedCompletion, completion);
    }

    [Fact]
    public void NotificationRetryOptions_DefaultsToDisabledWithThreeAttempts()
    {
        var options = new NotificationRetryOptions();

        Assert.False(options.EnableExhaustion);
        Assert.Equal(3, options.MaximumAttempts);
    }
}
