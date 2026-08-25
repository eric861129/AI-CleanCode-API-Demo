using System.Text.RegularExpressions;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed partial class ProductionBoundaryTests
{
    [Fact]
    public void UseCasesProductionSource_DoesNotReferenceOuterTechnologyTypes()
    {
        var repositoryRoot = FindRepositoryRoot();
        var useCasesPath = Path.Combine(repositoryRoot, "src", "WorkItems.Api", "UseCases");
        var source = string.Join(
            Environment.NewLine,
            Directory.GetFiles(useCasesPath, "*.cs", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .Select(File.ReadAllText));

        Assert.DoesNotContain("Microsoft.AspNetCore", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", source, StringComparison.Ordinal);
        Assert.DoesNotContain("WorkItemsDbContext", source, StringComparison.Ordinal);
        Assert.DoesNotContain("WorkItems.Api.Models", source, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "WorkItems.SimulatedExternalNotificationSdk",
            source,
            StringComparison.Ordinal);
        Assert.DoesNotMatch(EfEntityTypePattern(), source);
    }

    [Fact]
    public void SimulatedExternalNotificationSdkProject_DoesNotReferenceApiProject()
    {
        var repositoryRoot = FindRepositoryRoot();
        var projectPath = Path.Combine(
            repositoryRoot,
            "src",
            "WorkItems.SimulatedExternalNotificationSdk",
            "WorkItems.SimulatedExternalNotificationSdk.csproj");
        var projectSource = File.ReadAllText(projectPath);

        Assert.DoesNotContain("WorkItems.Api", projectSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ProjectReference", projectSource, StringComparison.Ordinal);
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

        throw new DirectoryNotFoundException("找不到 AiCleanCode.sln 所在的 Repository 根目錄。");
    }

    [GeneratedRegex(@"(?<![A-Za-z0-9_])WorkItem(?![A-Za-z0-9_])")]
    private static partial Regex EfEntityTypePattern();
}
