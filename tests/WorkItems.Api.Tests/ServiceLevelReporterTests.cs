using WorkItems.ServiceLevelReporter;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelReporterTests
{
    private static readonly DateTimeOffset CurrentUtc =
        new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Classify_HighPriorityFortyEightHoursOverdue_ReturnsEscalation()
    {
        var report = new ServiceLevelReport();

        var classification = report.Classify(
            "High",
            CurrentUtc.AddHours(-48),
            CurrentUtc);

        Assert.Equal("Escalation", classification);
    }

    [Fact]
    public void Classify_NormalPriorityTwelveHoursOverdue_ReturnsRegular()
    {
        var report = new ServiceLevelReport();

        var classification = report.Classify(
            "Normal",
            CurrentUtc.AddHours(-12),
            CurrentUtc);

        Assert.Equal("Regular", classification);
    }
}
