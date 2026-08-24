using WorkItems.ServiceLevelReporter;
using Xunit;

namespace WorkItems.ServiceLevel.Tests;

public sealed class ReporterApplicationTests
{
    [Fact]
    public void Run_HighPriority48HoursOverdue_WritesOnlyEscalation()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = ReporterApplication.Run(
            ["High", "2026-08-30T08:00:00Z", "2026-09-01T08:00:00Z"],
            output,
            error);

        Assert.Equal(0, exitCode);
        Assert.Equal($"Escalation{Environment.NewLine}", output.ToString());
        Assert.Equal(string.Empty, error.ToString());
    }

    [Fact]
    public void Run_NormalPriority12HoursOverdue_WritesOnlyRegular()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = ReporterApplication.Run(
            ["Normal", "2026-08-31T20:00:00Z", "2026-09-01T08:00:00Z"],
            output,
            error);

        Assert.Equal(0, exitCode);
        Assert.Equal($"Regular{Environment.NewLine}", output.ToString());
        Assert.Equal(string.Empty, error.ToString());
    }
}
