using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationProviderDependencyTests
{
    private const string ConcreteProviderNamespaceSegment = "NotificationProviders";

    [Fact]
    public void NotificationDeliveryUseCases_DoNotReferenceConcreteProviders()
    {
        var repositoryRoot = FindRepositoryRoot();
        var productionProjectDirectory = Path.Combine(
            repositoryRoot,
            "src",
            "WorkItems.Api");
        var useCaseDirectory = Path.Combine(
            productionProjectDirectory,
            "UseCases",
            "NotificationDelivery");
        var useCaseFiles = Directory
            .EnumerateFiles(useCaseDirectory, "*.cs", SearchOption.AllDirectories)
            .ToArray();
        Assert.NotEmpty(useCaseFiles);

        var violatingFiles = useCaseFiles
            .Where(path => File.ReadAllText(path).Contains(
                ConcreteProviderNamespaceSegment,
                StringComparison.Ordinal))
            .Concat(Directory
                .EnumerateFiles(
                    productionProjectDirectory,
                    "*.cs",
                    SearchOption.AllDirectories)
                .Where(path => !IsBuildOutput(productionProjectDirectory, path))
                .Where(path => File.ReadLines(path).Any(line =>
                    line.TrimStart().StartsWith("global using ", StringComparison.Ordinal) &&
                    line.Contains(
                        ConcreteProviderNamespaceSegment,
                        StringComparison.Ordinal))))
            .Select(path => Path.GetRelativePath(repositoryRoot, path))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(violatingFiles);
    }

    private static bool IsBuildOutput(string projectDirectory, string path)
    {
        var relativePath = Path.GetRelativePath(projectDirectory, path);
        return relativePath.StartsWith($"obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            relativePath.StartsWith($"bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AiCleanCode.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("找不到包含 AiCleanCode.sln 的 Repository 根目錄。");
    }
}
