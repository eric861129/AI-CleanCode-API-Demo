namespace WorkItems.Api;

/// <summary>
/// 定義通知失敗後是否耗盡重試，以及允許的累計嘗試次數上限。
/// </summary>
public sealed class NotificationRetryOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "NotificationRetry";

    /// <summary>
    /// 取得是否在通知嘗試達到上限時停止自動重試；預設停用。
    /// </summary>
    public bool EnableExhaustion { get; init; }

    /// <summary>
    /// 取得啟用重試耗盡行為時允許的累計嘗試次數；預設為三次。
    /// </summary>
    public int MaximumAttempts { get; init; } = 3;
}
