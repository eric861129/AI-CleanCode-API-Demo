namespace WorkItems.Api.Notifications;

/// <summary>
/// 通知供應商選擇設定。
/// </summary>
public sealed class NotificationOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "Notification";

    /// <summary>
    /// 取得未指定通知供應商時使用的名稱。
    /// </summary>
    public const string DefaultProvider = "Demo";

    /// <summary>
    /// 取得要使用的通知供應商名稱。
    /// </summary>
    public string Provider { get; init; } = DefaultProvider;
}

/// <summary>
/// Demo 通知供應商的 Host 設定。
/// </summary>
public sealed class DemoNotificationOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "DemoNotification";

    /// <summary>
    /// 取得會讓 Demo 通知回報失敗的標題文字。
    /// </summary>
    public string FailureTitleMarker { get; init; } = "[notify-fail]";
}

/// <summary>
/// Queued 通知供應商的 Host 設定。
/// </summary>
public sealed class QueuedNotificationOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "QueuedNotification";

    /// <summary>
    /// 取得會讓 Queued 通知回報失敗的標題文字。
    /// </summary>
    public string FailureTitleMarker { get; init; } = "[notify-fail]";
}
