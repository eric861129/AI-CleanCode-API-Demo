namespace WorkItems.Api;

/// <summary>
/// 定義通知重試耗盡行為的漸進啟用設定。
/// </summary>
public sealed class NotificationRetryOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "NotificationRetry";

    /// <summary>
    /// 取得是否在通知嘗試達上限後停止自動重試；預設停用。
    /// </summary>
    public bool EnableExhaustion { get; init; }

    /// <summary>
    /// 取得啟用耗盡行為後允許的通知嘗試上限；預設為三次。
    /// </summary>
    public int MaximumAttempts { get; init; } = 3;
}
