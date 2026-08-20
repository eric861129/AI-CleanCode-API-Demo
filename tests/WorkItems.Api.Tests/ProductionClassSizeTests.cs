using System.Text.RegularExpressions;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class ProductionClassSizeTests
{
    private const int MaximumPhysicalLineCount = 100;
    private static readonly Regex ClassDeclarationPattern = new(
        "^(?<indent>\\s*)(?:(?:public|internal|private|protected|sealed|abstract|static|partial)\\s+)*(?:class|record(?:\\s+class)?)\\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.CultureInvariant);

    [Fact]
    public void EveryProductionClassDeclaration_IsWithinPhysicalLineLimit()
    {
        var sourceDirectory = FindRepositoryRoot()
            .GetDirectories("src")
            .Single()
            .GetDirectories("WorkItems.Api")
            .Single();

        var oversizedClasses = sourceDirectory
            .EnumerateFiles("*.cs", SearchOption.AllDirectories)
            .Where(file => !file.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(MeasureClassDeclarations)
            .Where(measurement => measurement.PhysicalLineCount > MaximumPhysicalLineCount)
            .Select(measurement => $"{measurement.Name}: {measurement.PhysicalLineCount} 行")
            .ToArray();

        Assert.True(
            oversizedClasses.Length == 0,
            $"Production Class 宣告範圍不可超過 {MaximumPhysicalLineCount} 個實體行：{string.Join("、", oversizedClasses)}");
    }

    private static DirectoryInfo FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AiCleanCode.sln")))
            {
                return directory;
            }
        }

        throw new DirectoryNotFoundException("找不到包含 AiCleanCode.sln 的 Repository 根目錄。");
    }

    private static IEnumerable<ClassMeasurement> MeasureClassDeclarations(FileInfo sourceFile)
    {
        var lines = File.ReadAllLines(sourceFile.FullName);

        for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            var match = ClassDeclarationPattern.Match(lines[lineIndex]);
            if (!match.Success)
            {
                continue;
            }

            var endLineIndex = FindDeclarationEnd(lines, lineIndex, match.Groups["indent"].Value);
            yield return new ClassMeasurement(
                match.Groups["name"].Value,
                endLineIndex - lineIndex + 1);
        }
    }

    private static int FindDeclarationEnd(string[] lines, int declarationLineIndex, string indentation)
    {
        var bodyStarted = false;

        for (var lineIndex = declarationLineIndex; lineIndex < lines.Length; lineIndex++)
        {
            var trimmedLine = lines[lineIndex].Trim();
            if (!bodyStarted && trimmedLine.EndsWith(';'))
            {
                return lineIndex;
            }

            bodyStarted |= trimmedLine.EndsWith('{');

            if (bodyStarted && lines[lineIndex] == $"{indentation}}}")
            {
                return lineIndex;
            }
        }

        throw new InvalidDataException($"第 {declarationLineIndex + 1} 行的 Class 宣告沒有結尾。");
    }

    private sealed record ClassMeasurement(string Name, int PhysicalLineCount);
}
