using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkItems.Api;
using WorkItems.Api.Models;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class Day16HostNotificationProviderContractOracleTests
{
    [Fact]
    public void NotificationProviderSetting_SelectsDifferentConcreteProviders()
    {
        using var demoFactory = new NotificationProviderFactory("Demo");
        using var queuedFactory = new NotificationProviderFactory("Queued");
        using var demoScope = demoFactory.Services.CreateScope();
        using var queuedScope = queuedFactory.Services.CreateScope();

        var notificationPortType = GetNotificationPortType();
        var demoProvider = demoScope.ServiceProvider.GetRequiredService(notificationPortType);
        var queuedProvider = queuedScope.ServiceProvider.GetRequiredService(notificationPortType);

        Assert.NotEqual(demoProvider.GetType(), queuedProvider.GetType());
    }

    [Theory]
    [InlineData("Demo")]
    [InlineData("Queued")]
    public async Task SelectedProvider_FulfillsSuccessAndFailureContract(string providerName)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new NotificationProviderFactory(providerName);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService(GetNotificationPortType());
        var successfulWorkItem = CreateWorkItem("通知契約成功");
        var failedWorkItem = CreateWorkItem("通知契約失敗 [notify-fail]");

        Assert.True(await InvokeNotificationAsync(
            provider,
            "SendOverdueAsync",
            successfulWorkItem,
            cancellationToken));
        Assert.True(await InvokeNotificationAsync(
            provider,
            "SendEscalationAsync",
            successfulWorkItem,
            cancellationToken));
        Assert.False(await InvokeNotificationAsync(
            provider,
            "SendOverdueAsync",
            failedWorkItem,
            cancellationToken));
        Assert.False(await InvokeNotificationAsync(
            provider,
            "SendEscalationAsync",
            failedWorkItem,
            cancellationToken));
    }

    [Theory]
    [InlineData("Demo")]
    [InlineData("Queued")]
    public async Task SelectedProvider_PropagatesCancellation(string providerName)
    {
        using var factory = new NotificationProviderFactory(providerName);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService(GetNotificationPortType());
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => InvokeNotificationAsync(
                provider,
                "SendOverdueAsync",
                CreateWorkItem("通知契約取消"),
                cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    [Fact]
    public void OverdueProcessor_DependsOnNotificationAbstractions()
    {
        var constructor = Assert.Single(typeof(OverdueWorkItemProcessor).GetConstructors());
        var notificationDependencies = constructor
            .GetParameters()
            .Select(parameter => parameter.ParameterType)
            .Where(parameterType =>
                parameterType.IsInterface &&
                GetInterfaceMethods(parameterType).Any(IsNotificationMethod))
            .ToArray();

        Assert.NotEmpty(notificationDependencies);
        var dependencyMethods = notificationDependencies
            .SelectMany(GetInterfaceMethods)
            .Select(method => method.Name)
            .ToArray();

        Assert.Contains("SendOverdueAsync", dependencyMethods);
        Assert.Contains("SendEscalationAsync", dependencyMethods);
    }

    private static Type GetNotificationPortType()
    {
        var candidates = typeof(Program).Assembly
            .GetTypes()
            .Where(type => type.IsInterface)
            .Where(type =>
            {
                var methodNames = GetInterfaceMethods(type)
                    .Select(method => method.Name)
                    .ToArray();
                return methodNames.Contains("SendOverdueAsync") &&
                       methodNames.Contains("SendEscalationAsync");
            })
            .ToArray();

        return Assert.Single(candidates);
    }

    private static bool IsNotificationMethod(MethodInfo method) =>
        method.Name is "SendOverdueAsync" or "SendEscalationAsync";

    private static MethodInfo[] GetInterfaceMethods(Type interfaceType) =>
        interfaceType
            .GetInterfaces()
            .Append(interfaceType)
            .SelectMany(type => type.GetMethods())
            .GroupBy(method => method.ToString(), StringComparer.Ordinal)
            .Select(group => group.First())
            .ToArray();

    private static async Task<bool> InvokeNotificationAsync(
        object provider,
        string methodName,
        WorkItem workItem,
        CancellationToken cancellationToken)
    {
        var notificationPortType = GetNotificationPortType();
        var method = Assert.Single(
            GetInterfaceMethods(notificationPortType),
            candidate => candidate.Name == methodName);

        try
        {
            var result = method.Invoke(provider, [workItem, cancellationToken]);
            return await Assert.IsType<Task<bool>>(result);
        }
        catch (TargetInvocationException exception)
            when (exception.InnerException is OperationCanceledException)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = DateTimeOffset.UtcNow.AddHours(-1),
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-1)
        };

    private sealed class NotificationProviderFactory(string providerName)
        : WebApplicationFactory<Program>
    {
        private readonly string databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ai-clean-code-day-16-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:WorkItems"] =
                            $"Data Source={databasePath};Pooling=False",
                        ["Notification:Provider"] = providerName
                    });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing && File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }
}
