namespace WorkItems.Api.NotificationProviders.Demo;

/// <summary>
/// Demo 通知供應商的設定。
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
