using WorkItems.Api.Policies;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class AssignmentManagementEscalationPolicyTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RequiresEscalation_UnassignedWorkItemExactlyDue_ReturnsTrue(string? assignee)
    {
        var policy = new AssignmentManagementEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalation(
            assignee,
            CurrentUtc,
            CurrentUtc);

        Assert.True(requiresEscalation);
    }

    [Fact]
    public void RequiresEscalation_AssignedWorkItemExactlyDue_ReturnsFalse()
    {
        var policy = new AssignmentManagementEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalation(
            "assignment-owner@example.test",
            CurrentUtc,
            CurrentUtc);

        Assert.False(requiresEscalation);
    }

    [Fact]
    public void RequiresEscalation_UnassignedWorkItemBeforeDue_ReturnsFalse()
    {
        var policy = new AssignmentManagementEscalationPolicy();

        var requiresEscalation = policy.RequiresEscalation(
            null,
            CurrentUtc.AddMilliseconds(1),
            CurrentUtc);

        Assert.False(requiresEscalation);
    }
}
