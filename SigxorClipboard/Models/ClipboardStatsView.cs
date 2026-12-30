namespace SigxorClipboard.Models;

/// <summary>剪贴板保留窗口内的统计（总条数 / 文本 / 图片）。</summary>
public sealed class ClipboardStatsView
{
    public int Total { get; init; }
    public int Text { get; init; }
    public int Image { get; init; }
    public int RetentionDays { get; init; }
}
