using WorkItems.SimulatedExternalNotificationSdk;
using Xunit;

namespace WorkItems.Api.Tests;

public sealed class SimulatedExternalNotificationSdkLearningTests
{
    [Fact]
    public async Task SendAsync_WithSupportedRequest_ReturnsAcceptedResponse()
    {
        var client = new SimulatedExternalNotificationClient();
        var request = new SimulatedExternalNotificationRequest(
            "learning-accepted",
            "work-item-overdue",
            "owner@example.test",
            "一般逾期通知");

        var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(SimulatedExternalNotificationStatusCode.Accepted, response.StatusCode);
        Assert.NotEmpty(response.ProviderRequestId);
    }

    [Fact]
    public async Task SendAsync_WithAcceptedIdempotencyKeyAgain_ReturnsDuplicateResponse()
    {
        var client = new SimulatedExternalNotificationClient();
        var request = new SimulatedExternalNotificationRequest(
            "learning-duplicate",
            "work-item-overdue",
            "owner@example.test",
            "重複逾期通知");

        var accepted = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);
        var duplicate = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(
            SimulatedExternalNotificationStatusCode.DuplicateRequest,
            duplicate.StatusCode);
        Assert.Equal(accepted.ProviderRequestId, duplicate.ProviderRequestId);
    }

    [Fact]
    public async Task SendAsync_WithRejectedSubject_ReturnsRejectedResponse()
    {
        var client = new SimulatedExternalNotificationClient();
        var request = new SimulatedExternalNotificationRequest(
            "learning-rejected",
            "work-item-overdue",
            "owner@example.test",
            "[sdk-reject] Provider 拒絕");

        var response = await client.SendAsync(
            request,
            TestContext.Current.CancellationToken);

        Assert.Equal(SimulatedExternalNotificationStatusCode.Rejected, response.StatusCode);
        Assert.NotEmpty(response.ProviderRequestId);
    }

    [Fact]
    public async Task SendAsync_WhenProviderIsUnavailable_ThrowsProviderException()
    {
        var client = new SimulatedExternalNotificationClient();
        var request = new SimulatedExternalNotificationRequest(
            "learning-provider-failure",
            "work-item-overdue",
            "owner@example.test",
            "[sdk-provider-fail] Provider 失效");

        var exception = await Assert.ThrowsAsync<SimulatedExternalNotificationProviderException>(
            () => client.SendAsync(request, TestContext.Current.CancellationToken));

        Assert.Equal("模擬外部通知 Provider 無法使用。", exception.Message);
    }

    [Fact]
    public async Task SendAsync_WithCanceledToken_PropagatesCancellation()
    {
        var client = new SimulatedExternalNotificationClient();
        var request = new SimulatedExternalNotificationRequest(
            "learning-canceled",
            "work-item-overdue",
            "owner@example.test",
            "取消通知");
        using var cancellationSource = new CancellationTokenSource();
        await cancellationSource.CancelAsync();

        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => client.SendAsync(request, cancellationSource.Token));

        Assert.Equal(cancellationSource.Token, exception.CancellationToken);
    }
}
