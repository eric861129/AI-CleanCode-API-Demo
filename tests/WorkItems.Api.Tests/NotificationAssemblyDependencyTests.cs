using System.Reflection;
using WorkItems.Api.UseCases.NotificationDelivery;
using WorkItems.Notifications.Contracts;
using WorkItems.Notifications.Plugins;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationAssemblyDependencyTests
{
    [Fact]
    public void ContractsAssembly_DoesNotReferenceApiOrPlugins()
    {
        var contractsAssembly = typeof(INotificationDeliveryProvider).Assembly;

        AssertDoesNotReference(contractsAssembly, typeof(Program).Assembly);
        AssertDoesNotReference(contractsAssembly, typeof(DemoNotificationProvider).Assembly);
    }

    [Fact]
    public void PluginsAssembly_ReferencesContractsButNotApi()
    {
        var pluginsAssembly = typeof(DemoNotificationProvider).Assembly;

        AssertReferences(pluginsAssembly, typeof(INotificationDeliveryProvider).Assembly);
        AssertDoesNotReference(pluginsAssembly, typeof(Program).Assembly);
    }

    [Fact]
    public void DispatchPolicy_DependsOnStableProviderContract()
    {
        var constructor = Assert.Single(typeof(NotificationDispatchPolicy).GetConstructors());
        var parameter = Assert.Single(constructor.GetParameters());

        Assert.Equal(typeof(INotificationDeliveryProvider), parameter.ParameterType);
    }

    [Fact]
    public void DeliveryRequest_ContainsOnlyRequiredSimpleData()
    {
        var properties = typeof(NotificationDeliveryRequest)
            .GetProperties()
            .ToDictionary(property => property.Name, property => property.PropertyType);

        Assert.Equal(4, properties.Count);
        Assert.Equal(typeof(Guid), properties[nameof(NotificationDeliveryRequest.WorkItemId)]);
        Assert.Equal(typeof(string), properties[nameof(NotificationDeliveryRequest.Title)]);
        Assert.Equal(
            typeof(NotificationDeliveryKind),
            properties[nameof(NotificationDeliveryRequest.Kind)]);
        Assert.Equal(
            typeof(string),
            properties[nameof(NotificationDeliveryRequest.IdempotencyKey)]);
    }

    private static void AssertReferences(Assembly source, Assembly target) =>
        Assert.Contains(
            source.GetReferencedAssemblies(),
            reference => reference.Name == target.GetName().Name);

    private static void AssertDoesNotReference(Assembly source, Assembly target) =>
        Assert.DoesNotContain(
            source.GetReferencedAssemblies(),
            reference => reference.Name == target.GetName().Name);
}
