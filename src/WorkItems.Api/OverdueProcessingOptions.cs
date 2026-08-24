namespace WorkItems.Api;

/// <summary>
/// 定義排程逾期處理的啟用狀態與執行間隔。
/// </summary>
public sealed class OverdueProcessingOptions
{
    /// <summary>
    /// 取得設定區段名稱。
    /// </summary>
    public const string SectionName = "OverdueProcessing";

    /// <summary>
    /// 取得是否啟用排程逾期處理；預設停用。
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// 取得每次排程處理之間的秒數；預設為六十秒。
    /// </summary>
    public int IntervalSeconds { get; init; } = 60;
}
