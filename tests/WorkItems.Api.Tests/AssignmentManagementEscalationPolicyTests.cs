using WorkItems.Api.Models;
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
    public void RequiresEscalationNotification_UnassignedExactlyDue_ReturnsTrue(
        string? assignee)
    {
        var policy = new AssignmentManagementEscalationPolicy();
        var workItem = CreateWorkItem(CurrentUtc, assignee);

        var result = policy.RequiresEscalationNotification(workItem, CurrentUtc);

        Assert.True(result);
    }

    [Fact]
    public void RequiresEscalationNotification_AssignedExactlyDue_ReturnsFalse()
    {
        var policy = new AssignmentManagementEscalationPolicy();
        var workItem = CreateWorkItem(CurrentUtc, "owner@example.test");

        var result = policy.RequiresEscalationNotification(workItem, CurrentUtc);

        Assert.False(result);
    }

    [Fact]
    public void RequiresEscalationNotification_UnassignedBeforeDue_ReturnsFalse()
    {
        var policy = new AssignmentManagementEscalationPolicy();
        var workItem = CreateWorkItem(CurrentUtc.AddMilliseconds(1), assignee: null);

        var result = policy.RequiresEscalationNotification(workItem, CurrentUtc);

        Assert.False(result);
    }

    private static WorkItem CreateWorkItem(DateTimeOffset dueAtUtc, string? assignee)
    {
        var workItem = new WorkItem
        {
            Id = Guid.NewGuid(),
            Title = "派工管理政策測試",
            Priority = "Normal",
            DueAtUtc = dueAtUtc,
            CreatedAtUtc = dueAtUtc.AddDays(-1)
        };
        typeof(WorkItem)
            .GetProperty(nameof(WorkItem.Assignee))!
            .SetValue(workItem, assignee);
        return workItem;
    }
}
