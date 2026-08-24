namespace WorkItems.Api.NotificationProviders.Queued;

/// <summary>
/// Queued 通知供應商的設定。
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
