using Microsoft.Extensions.Options;
using WorkItems.Api.Models;
using WorkItems.Api.Notifications;
using WorkItems.Api.Ports;
using Xunit;

namespace WorkItems.Api.Tests;

/// <summary>
/// 固定所有逾期通知供應端都必須遵守的共同契約。
/// </summary>
public abstract class NotificationProviderContractTests
{
    private const string FailureTitleMarker = "[notify-fail]";

    [Fact]
    public async Task Provider_RegularOverdueNotification_ReturnsSuccess()
    {
        var provider = CreateProvider();
        var workItem = CreateWorkItem("一般逾期通知");

        var succeeded = await provider.SendOverdueAsync(
            workItem,
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Fact]
    public async Task Provider_EscalationNotification_ReturnsSuccess()
    {
        var provider = CreateProvider();
        var workItem = CreateWorkItem("升級逾期通知");

        var succeeded = await provider.SendEscalationAsync(
            workItem,
            TestContext.Current.CancellationToken);

        Assert.True(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Provider_TitleContainsFailureMarker_ReturnsFailure(bool useEscalation)
    {
        var provider = CreateProvider();
        var workItem = CreateWorkItem($"通知{FailureTitleMarker}失敗");

        var succeeded = useEscalation
            ? await provider.SendEscalationAsync(workItem, TestContext.Current.CancellationToken)
            : await provider.SendOverdueAsync(workItem, TestContext.Current.CancellationToken);

        Assert.False(succeeded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Provider_CanceledToken_PropagatesCancellation(bool useEscalation)
    {
        var provider = CreateProvider();
        var workItem = CreateWorkItem("取消通知");
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                if (useEscalation)
                {
                    await provider.SendEscalationAsync(workItem, cancellationSource.Token);
                    return;
                }

                await provider.SendOverdueAsync(workItem, cancellationSource.Token);
            });

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }

    /// <summary>
    /// 建立要接受共同契約驗證的通知供應端。
    /// </summary>
    /// <returns>通知供應端。</returns>
    protected abstract IOverdueNotificationPort CreateProvider();

    private static WorkItem CreateWorkItem(string title) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Priority = "Normal",
            DueAtUtc = DateTimeOffset.UnixEpoch,
            CreatedAtUtc = DateTimeOffset.UnixEpoch
        };
}

/// <summary>
/// 將共同通知契約套用到 Demo 供應端。
/// </summary>
public sealed class DemoNotificationProviderContractTests : NotificationProviderContractTests
{
    /// <inheritdoc />
    protected override IOverdueNotificationPort CreateProvider() =>
        new DemoNotificationGateway(
            Options.Create(
                new DemoNotificationOptions
                {
                    FailureTitleMarker = "[notify-fail]"
                }));
}

/// <summary>
/// 將共同通知契約套用到 Queued 供應端。
/// </summary>
public sealed class QueuedNotificationProviderContractTests : NotificationProviderContractTests
{
    /// <inheritdoc />
    protected override IOverdueNotificationPort CreateProvider() =>
        new QueuedNotificationGateway();
}
