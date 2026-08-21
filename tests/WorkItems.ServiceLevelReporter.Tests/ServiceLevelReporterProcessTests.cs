using System.Diagnostics;
using Xunit;

namespace WorkItems.ServiceLevelReporter.Tests;

public sealed class ServiceLevelReporterProcessTests
{
    [Theory]
    [InlineData("High", "2026-08-30T08:00:00Z", "Escalation")]
    [InlineData("Normal", "2026-08-31T20:00:00Z", "Regular")]
    public async Task Reporter_WithValidServiceLevelInputs_WritesExpectedClassification(
        string priority,
        string dueAtUtc,
        string expectedOutput)
    {
        var reporterAssemblyPath = Path.Combine(
            AppContext.BaseDirectory,
            "WorkItems.ServiceLevelReporter.dll");
        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(reporterAssemblyPath);
        startInfo.ArgumentList.Add(priority);
        startInfo.ArgumentList.Add(dueAtUtc);
        startInfo.ArgumentList.Add("2026-09-01T08:00:00Z");

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("無法啟動 Service Level Reporter 測試程序。");
        var cancellationToken = TestContext.Current.CancellationToken;
        var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var standardOutput = await standardOutputTask;
        var standardError = await standardErrorTask;
        Assert.Equal(0, process.ExitCode);
        Assert.Equal(expectedOutput, standardOutput.Trim());
        Assert.Equal(string.Empty, standardError);
    }
}
