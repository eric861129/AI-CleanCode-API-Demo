using System.Text.RegularExpressions;
using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Api.UseCases.OverdueProcessing;
using WorkItems.Api.UseCases.WorkItemLifecycle;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed partial class ProductionBoundaryTests
{
    [Fact]
    public void ApiUseCaseTypes_AreOwnedByUseCasesNamespace()
    {
        Type[] highLevelPolicyTypes =
        [
            typeof(IOverdueWorkItemProcessor),
            typeof(OverdueWorkItemProcessor),
            typeof(OverdueProcessingSummary),
            typeof(IOverdueWorkItemMarker),
            typeof(AssignmentManagementEscalationPolicy),
            typeof(INotificationOutboxDispatcher),
            typeof(NotificationDispatchSummary),
            typeof(IWorkItemNotificationSender),
            typeof(WorkItemNotification),
            typeof(IOverdueNotificationRetryScheduler),
            typeof(OverdueNotificationRetryScheduleResult),
            typeof(NotificationDispatchPolicy),
            typeof(NotificationDeliveryRoute),
            typeof(NotificationDispatchCompletion)
        ];
        var typesOutsideUseCasesNamespace = highLevelPolicyTypes
            .Where(type => type.Namespace is null || !type.Namespace.StartsWith(
                "WorkItems.Api.UseCases.",
                StringComparison.Ordinal))
            .Select(type => type.FullName ?? type.Name)
            .ToArray();

        Assert.True(
            typesOutsideUseCasesNamespace.Length == 0,
            $"Dependency Rule 違規：API Use Case 高階政策型別必須由 WorkItems.Api.UseCases Namespace 擁有。{Environment.NewLine}" +
            string.Join(Environment.NewLine, typesOutsideUseCasesNamespace));
    }

    [Fact]
    public void ApiUseCaseProductionSource_DoesNotReferenceOuterTechnologyTypes()
    {
        var repositoryRoot = FindRepositoryRoot();
        var productionPath = Path.Combine(repositoryRoot, "src", "WorkItems.Api");
        var highLevelPolicySources = Directory
            .GetFiles(productionPath, "*.cs", SearchOption.AllDirectories)
            .Select(path => new { Path = path, Source = File.ReadAllText(path) })
            .Where(file => UseCasesNamespacePattern().IsMatch(file.Source))
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .ToArray();
        Assert.True(
            highLevelPolicySources.Length > 0,
            "Architecture Test 設定錯誤：沒有找到 WorkItems.Api.UseCases Production Source。");
        var forbiddenReferences = new[]
        {
            "Microsoft.AspNetCore",
            "Microsoft.EntityFrameworkCore",
            "WorkItems.Api.Contracts",
            "WorkItems.Api.Data",
            "WorkItemsDbContext",
            "WorkItems.Api.Models",
            "WorkItems.SimulatedExternalNotificationSdk"
        };
        var violations = new List<string>();

        foreach (var file in highLevelPolicySources)
        {
            var relativePath = Path.GetRelativePath(repositoryRoot, file.Path);

            foreach (var forbiddenReference in forbiddenReferences)
            {
                if (file.Source.Contains(forbiddenReference, StringComparison.Ordinal))
                {
                    violations.Add($"{relativePath}: 禁止引用 {forbiddenReference}");
                }
            }

            if (EfEntityTypePattern().IsMatch(file.Source))
            {
                violations.Add($"{relativePath}: 禁止跨界使用 EF Entity WorkItem");
            }
        }

        if (violations.Count > 0)
        {
            Assert.Fail(
                "Dependency Rule 違規：API Use Case 高階政策（協調器、Port、跨邊界資料）" +
                $"不得引用外層 Delivery Contract、Framework、Persistence 或具體 Adapter。{Environment.NewLine}" +
                string.Join(Environment.NewLine, violations.Select(violation => $"- {violation}")));
        }
    }

    [Fact]
    public void ServiceLevelPolicyProject_DoesNotReferenceOuterProjectsOrPackages()
    {
        var repositoryRoot = FindRepositoryRoot();
        var projectPath = Path.Combine(
            repositoryRoot,
            "src",
            "WorkItems.ServiceLevel",
            "WorkItems.ServiceLevel.csproj");
        var projectSource = File.ReadAllText(projectPath);
        var forbiddenReferences = new[] { "PackageReference", "ProjectReference" };
        var violations = forbiddenReferences
            .Where(reference => projectSource.Contains(reference, StringComparison.Ordinal))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            "Dependency Rule 違規：獨立的 Service Level 高階政策 Assembly " +
            $"不得引用外層 Project 或 Package。{Environment.NewLine}" +
            string.Join(Environment.NewLine, violations));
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

    [Fact]
    public void WorkItemsController_DoesNotCallNotificationSenderDirectly()
    {
        var repositoryRoot = FindRepositoryRoot();
        var controllerPath = Path.Combine(
            repositoryRoot,
            "src",
            "WorkItems.Api",
            "WorkItemsController.cs");
        var controllerSource = File.ReadAllText(controllerPath);

        Assert.DoesNotContain(
            "IWorkItemNotificationSender",
            controllerSource,
            StringComparison.Ordinal);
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

    [GeneratedRegex(@"^\s*namespace WorkItems\.Api\.UseCases(?:[.;])", RegexOptions.Multiline)]
    private static partial Regex UseCasesNamespacePattern();
}
