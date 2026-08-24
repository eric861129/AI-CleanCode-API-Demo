using WorkItems.Api.UseCases.WorkItemLifecycle;
using WorkItems.ServiceLevel;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class EscalationPolicyTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssignmentManagementPolicy_UnassignedWorkItemExactlyDue_RequiresEscalation(
        string? assignee)
    {
        var policy = new AssignmentManagementEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalationNotification(
            assignee,
            CurrentUtc,
            CurrentUtc);

        Assert.True(requiresEscalation);
    }

    [Fact]
    public void AssignmentManagementPolicy_AssignedWorkItemExactlyDue_DoesNotRequireEscalation()
    {
        var policy = new AssignmentManagementEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalationNotification(
            "owner@example.test",
            CurrentUtc,
            CurrentUtc);

        Assert.False(requiresEscalation);
    }

    [Fact]
    public void AssignmentManagementPolicy_UnassignedWorkItemBeforeDue_DoesNotRequireEscalation()
    {
        var policy = new AssignmentManagementEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalationNotification(
            null,
            CurrentUtc.AddMilliseconds(1),
            CurrentUtc);

        Assert.False(requiresEscalation);
    }

    [Theory]
    [InlineData("High", 24)]
    [InlineData("Normal", 72)]
    public void ServiceLevelPolicy_WorkItemAtEscalationThreshold_RequiresEscalation(
        string priority,
        int overdueHours)
    {
        var policy = new ServiceLevelEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalationNotification(
            priority,
            CurrentUtc.AddHours(-overdueHours),
            CurrentUtc);

        Assert.True(requiresEscalation);
    }

    [Theory]
    [InlineData("High", 24)]
    [InlineData("Normal", 72)]
    public void ServiceLevelPolicy_WorkItemBeforeEscalationThreshold_DoesNotRequireEscalation(
        string priority,
        int overdueHours)
    {
        var policy = new ServiceLevelEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalationNotification(
            priority,
            CurrentUtc.AddHours(-overdueHours).AddMilliseconds(1),
            CurrentUtc);

        Assert.False(requiresEscalation);
    }
}
