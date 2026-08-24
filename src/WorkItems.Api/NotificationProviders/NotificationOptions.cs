namespace WorkItems.Api.NotificationProviders;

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
