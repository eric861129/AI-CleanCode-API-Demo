using System.Diagnostics;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ServiceLevelReporterTests
{
    [Fact]
    public async Task Reporter_HighPriorityFortyEightHoursOverdue_OutputsEscalation()
    {
        var output = await RunReporterAsync(
            "High",
            "2026-09-01T08:00:00Z",
            "2026-09-03T08:00:00Z");

        Assert.Equal($"Escalation{Environment.NewLine}", output);
    }

    [Fact]
    public async Task Reporter_NormalPriorityTwelveHoursOverdue_OutputsRegular()
    {
        var output = await RunReporterAsync(
            "Normal",
            "2026-09-02T20:00:00Z",
            "2026-09-03T08:00:00Z");

        Assert.Equal($"Regular{Environment.NewLine}", output);
    }

    private static async Task<string> RunReporterAsync(
        string priority,
        string dueAtUtc,
        string currentUtc)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repositoryRoot = FindRepositoryRoot();
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent?.Name
            ?? throw new InvalidOperationException("無法判斷測試組態。");
        var reporterAssemblyPath = Path.Combine(
            repositoryRoot,
            "src",
            "WorkItems.ServiceLevelReporter",
            "bin",
            configuration,
            "net10.0",
            "WorkItems.ServiceLevelReporter.dll");

        var startInfo = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(reporterAssemblyPath);
        startInfo.ArgumentList.Add(priority);
        startInfo.ArgumentList.Add(dueAtUtc);
        startInfo.ArgumentList.Add(currentUtc);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("無法啟動 Service Level Reporter。");
        var standardOutputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var standardErrorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);
        var standardOutput = await standardOutputTask;
        var standardError = await standardErrorTask;

        Assert.True(
            process.ExitCode == 0,
            $"Reporter 結束碼為 {process.ExitCode}。stderr: {standardError}");

        return standardOutput;
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AiCleanCode.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("找不到 Repository 根目錄。");
    }
}
