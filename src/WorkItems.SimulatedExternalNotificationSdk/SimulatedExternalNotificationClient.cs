using System.Collections.Concurrent;

namespace WorkItems.SimulatedExternalNotificationSdk;

/// <summary>
/// 表示模擬外部通知 SDK 的回應狀態碼。
/// </summary>
public enum SimulatedExternalNotificationStatusCode
{
    /// <summary>
    /// Provider 已接受通知請求。
    /// </summary>
    Accepted = 202,

    /// <summary>
    /// Provider 已接受過相同冪等鍵的請求。
    /// </summary>
    DuplicateRequest = 208,

    /// <summary>
    /// Provider 拒絕通知請求。
    /// </summary>
    Rejected = 422
}

/// <summary>
/// 表示送入模擬外部通知 SDK 的請求。
/// </summary>
/// <param name="IdempotencyKey">Provider 用來辨識重複請求的冪等鍵。</param>
/// <param name="NotificationCode">Provider 定義的通知代碼。</param>
/// <param name="Recipient">Provider 使用的通知對象。</param>
/// <param name="Subject">通知主旨。</param>
public sealed record SimulatedExternalNotificationRequest(
    string IdempotencyKey,
    string NotificationCode,
    string Recipient,
    string Subject);

/// <summary>
/// 表示模擬外部通知 SDK 的回應。
/// </summary>
/// <param name="StatusCode">Provider 回傳的狀態碼。</param>
/// <param name="ProviderRequestId">Provider 配發的請求識別碼。</param>
public sealed record SimulatedExternalNotificationResponse(
    SimulatedExternalNotificationStatusCode StatusCode,
    string ProviderRequestId);

/// <summary>
/// 表示模擬外部通知 Provider 本身無法完成呼叫。
/// </summary>
public sealed class SimulatedExternalNotificationProviderException(string message)
    : Exception(message);

/// <summary>
/// 提供可控制且不進行網路呼叫的模擬外部通知 SDK 公開入口。
/// </summary>
public sealed class SimulatedExternalNotificationClient
{
    /// <summary>
    /// 取得會讓模擬 Provider 回傳拒絕狀態的主旨標記。
    /// </summary>
    public const string RejectedSubjectMarker = "[sdk-reject]";

    /// <summary>
    /// 取得會讓模擬 Provider 擲回失效例外的主旨標記。
    /// </summary>
    public const string ProviderFailureSubjectMarker = "[sdk-provider-fail]";

    private readonly ConcurrentDictionary<string, string> acceptedRequests = new();

    /// <summary>
    /// 傳送一筆模擬外部通知。
    /// </summary>
    /// <param name="request">SDK 自有的通知請求。</param>
    /// <param name="cancellationToken">取消權杖。</param>
    /// <returns>SDK 自有的通知回應。</returns>
    public Task<SimulatedExternalNotificationResponse> SendAsync(
        SimulatedExternalNotificationRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var providerRequestId = $"simulated-request-{Guid.NewGuid():N}";
        if (request.Subject.Contains(
                ProviderFailureSubjectMarker,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new SimulatedExternalNotificationProviderException(
                "模擬外部通知 Provider 無法使用。");
        }

        if (request.Subject.Contains(RejectedSubjectMarker, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new SimulatedExternalNotificationResponse(
                SimulatedExternalNotificationStatusCode.Rejected,
                providerRequestId));
        }

        if (!acceptedRequests.TryAdd(request.IdempotencyKey, providerRequestId))
        {
            return Task.FromResult(new SimulatedExternalNotificationResponse(
                SimulatedExternalNotificationStatusCode.DuplicateRequest,
                acceptedRequests[request.IdempotencyKey]));
        }

        return Task.FromResult(new SimulatedExternalNotificationResponse(
            SimulatedExternalNotificationStatusCode.Accepted,
            providerRequestId));
    }
}
