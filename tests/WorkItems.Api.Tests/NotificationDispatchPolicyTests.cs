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
        var policy = CreatePolicy();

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
        var policy = CreatePolicy();

        var route = policy.SelectDeliveryRoute(notificationKind);

        Assert.Equal(expectedRoute, route);
    }

    [Fact]
    public void DecideCompletion_WhenExhaustionIsDisabled_SchedulesRetryAfterLimit()
    {
        var policy = CreatePolicy(enableExhaustion: false, maximumAttempts: 3);

        var completion = policy.DecideCompletion(acknowledged: false, attemptCount: 3);

        Assert.Equal(NotificationDispatchCompletion.ScheduleRetry, completion);
    }

    [Fact]
    public void DecideCompletion_BeforeMaximumAttempts_SchedulesRetry()
    {
        var policy = CreatePolicy(enableExhaustion: true, maximumAttempts: 3);

        var completion = policy.DecideCompletion(acknowledged: false, attemptCount: 2);

        Assert.Equal(NotificationDispatchCompletion.ScheduleRetry, completion);
    }

    [Fact]
    public void DecideCompletion_AtMaximumAttempts_MarksExhausted()
    {
        var policy = CreatePolicy(enableExhaustion: true, maximumAttempts: 3);

        var completion = policy.DecideCompletion(acknowledged: false, attemptCount: 3);

        Assert.Equal(NotificationDispatchCompletion.MarkExhausted, completion);
    }

    [Fact]
    public void DecideCompletion_WhenAcknowledgedAtMaximumAttempts_MarksSent()
    {
        var policy = CreatePolicy(enableExhaustion: true, maximumAttempts: 3);

        var completion = policy.DecideCompletion(acknowledged: true, attemptCount: 3);

        Assert.Equal(NotificationDispatchCompletion.MarkSent, completion);
    }

    private static NotificationDispatchPolicy CreatePolicy(
        bool enableExhaustion = false,
        int maximumAttempts = 3) =>
        new(new NotificationRetryOptions
        {
            EnableExhaustion = enableExhaustion,
            MaximumAttempts = maximumAttempts
        });
}
