using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class NotificationRetryOptionsTests
{
    [Fact]
    public void NotificationRetryOptions_WithoutOverrides_UsesSafeRolloutDefaults()
    {
        using var factory = new WorkItemsApiFactory();

        var options = factory.Services
            .GetRequiredService<IOptions<NotificationRetryOptions>>()
            .Value;

        Assert.False(options.EnableExhaustion);
        Assert.Equal(3, options.MaximumAttempts);
    }

    [Fact]
    public void NotificationRetryOptions_WhenExhaustionHasNoAttempts_RejectsHostStartup()
    {
        using var factory = new WorkItemsApiFactory(
            notificationRetryOptions: new NotificationRetryOptions
            {
                EnableExhaustion = true,
                MaximumAttempts = 0
            });

        var exception = Assert.Throws<OptionsValidationException>(
            () => factory.CreateClient());

        Assert.Contains(
            "啟用通知重試耗盡行為時，最大嘗試次數必須大於零。",
            exception.Failures);
    }
}
