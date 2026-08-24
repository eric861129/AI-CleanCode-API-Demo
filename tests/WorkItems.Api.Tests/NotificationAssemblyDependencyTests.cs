using System.Reflection;
using WorkItems.NotificationContracts;
using WorkItems.NotificationProviders;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationAssemblyDependencyTests
{
    private static readonly string[] ForbiddenAssemblyPrefixes =
    [
        "Microsoft.AspNetCore",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Extensions.Hosting",
        "WorkItems.Api"
    ];

    [Fact]
    public void ContractAssembly_DoesNotReferenceApiOrProviderAssemblies()
    {
        var referencedAssemblies = typeof(IWorkItemNotificationSender)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.DoesNotContain("WorkItems.Api", referencedAssemblies);
        Assert.DoesNotContain("WorkItems.NotificationProviders", referencedAssemblies);
        Assert.DoesNotContain(
            referencedAssemblies,
            IsForbiddenAssemblyReference);
    }

    [Fact]
    public void ProviderAssembly_ReferencesContractButDoesNotReferenceApi()
    {
        var referencedAssemblies = typeof(DemoNotificationGateway)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("WorkItems.NotificationContracts", referencedAssemblies);
        Assert.DoesNotContain("WorkItems.Api", referencedAssemblies);
        Assert.DoesNotContain(
            referencedAssemblies,
            IsForbiddenAssemblyReference);
        Assert.All(
            referencedAssemblies,
            assemblyName => Assert.True(
                assemblyName == "WorkItems.NotificationContracts" ||
                assemblyName?.StartsWith("System.", StringComparison.Ordinal) == true,
                $"Provider Assembly 出現契約以外的外部依賴：{assemblyName}"));
    }

    [Fact]
    public void ContractAssembly_PublicBoundaryContainsOnlyContractAndSimpleClrTypes()
    {
        var contractAssembly = typeof(IWorkItemNotificationSender).Assembly;
        var senderInterfaceTypes = typeof(IWorkItemNotificationSender)
            .GetMethods()
            .SelectMany(method =>
                method.GetParameters()
                    .Select(parameter => parameter.ParameterType)
                    .Append(method.ReturnType));
        var notificationDataTypes = typeof(WorkItemNotification)
            .GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .Concat(
                typeof(WorkItemNotification)
                    .GetProperties()
                    .Select(property => property.PropertyType));
        var exposedTypes = senderInterfaceTypes
            .Concat(notificationDataTypes)
            .Distinct()
            .ToArray();

        Assert.All(
            contractAssembly.GetExportedTypes(),
            type => Assert.Equal(contractAssembly, type.Assembly));
        Assert.All(
            exposedTypes,
            type => Assert.True(
                IsContractOrSimpleClrType(type, contractAssembly),
                $"通知契約公開了不允許的型別：{type.FullName}"));
        Assert.All(
            typeof(WorkItemNotification).GetProperties(),
            property => Assert.Equal(typeof(string), property.PropertyType));
    }

    private static bool IsContractOrSimpleClrType(Type type, Assembly contractAssembly)
    {
        if (type.Assembly == contractAssembly ||
            type == typeof(string) ||
            type == typeof(bool) ||
            type == typeof(CancellationToken) ||
            type == typeof(void))
        {
            return true;
        }

        return type.IsGenericType &&
            type.GetGenericTypeDefinition() == typeof(Task<>) &&
            type.GetGenericArguments().All(argument =>
                IsContractOrSimpleClrType(argument, contractAssembly));
    }

    private static bool IsForbiddenAssemblyReference(string? assemblyName) =>
        assemblyName is not null &&
        ForbiddenAssemblyPrefixes.Any(prefix =>
            assemblyName.StartsWith(prefix, StringComparison.Ordinal));
}
