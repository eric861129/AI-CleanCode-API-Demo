using WorkItems.NotificationDelivery;
using WorkItems.WorkItemLifecycle;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class AssemblyBoundaryTests
{
    [Fact]
    public void UseCaseAssemblies_DoNotReferenceEachOtherOrApi()
    {
        var lifecycleAssembly = typeof(OverdueWorkItemLifecycle).Assembly;
        var notificationDeliveryAssembly = typeof(NotificationOutboxDispatcher).Assembly;

        Assert.DoesNotContain(
            lifecycleAssembly.GetReferencedAssemblies(),
            reference => reference.Name is "WorkItems.NotificationDelivery" or "WorkItems.Api");
        Assert.DoesNotContain(
            notificationDeliveryAssembly.GetReferencedAssemblies(),
            reference => reference.Name is "WorkItems.WorkItemLifecycle" or "WorkItems.Api");
    }

    [Fact]
    public void ApiAssembly_ReferencesBothUseCaseAssemblies()
    {
        var referencedAssemblyNames = typeof(Program).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("WorkItems.WorkItemLifecycle", referencedAssemblyNames);
        Assert.Contains("WorkItems.NotificationDelivery", referencedAssemblyNames);
    }

    [Fact]
    public void UseCaseAssemblies_HaveNoExecutableEntryPoint()
    {
        Assert.Null(typeof(OverdueWorkItemLifecycle).Assembly.EntryPoint);
        Assert.Null(typeof(NotificationOutboxDispatcher).Assembly.EntryPoint);
        Assert.NotNull(typeof(Program).Assembly.EntryPoint);
    }
}
