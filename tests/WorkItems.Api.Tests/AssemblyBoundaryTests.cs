using System.Reflection;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class AssemblyBoundaryTests
{
    [Fact]
    public void ProductionAssemblies_KeepUseCasesIndependentAndApiAsOnlyHost()
    {
        var domain = Assembly.Load("WorkItems.Domain");
        var lifecycle = Assembly.Load("WorkItems.WorkItemLifecycle");
        var delivery = Assembly.Load("WorkItems.NotificationDelivery");
        var api = typeof(Program).Assembly;

        AssertReferences(domain);
        AssertReferences(
            lifecycle,
            "WorkItems.Domain",
            "WorkItems.ServiceLevel");
        AssertReferences(delivery);
        AssertReferences(
            api,
            "WorkItems.Domain",
            "WorkItems.NotificationDelivery",
            "WorkItems.ServiceLevel",
            "WorkItems.WorkItemLifecycle");

        Assert.Null(domain.EntryPoint);
        Assert.Null(lifecycle.EntryPoint);
        Assert.Null(delivery.EntryPoint);
        Assert.NotNull(api.EntryPoint);
    }

    private static void AssertReferences(
        Assembly assembly,
        params string[] expectedWorkItemsReferences)
    {
        var actualReferences = assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null && name.StartsWith(
                "WorkItems.",
                StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedWorkItemsReferences, actualReferences);
    }
}
