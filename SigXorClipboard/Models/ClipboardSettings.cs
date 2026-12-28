namespace SigXorClipboard.Models;

/// <summary>剪贴板设置（持久化到 文档\FNSoftware\SigXorClipboard\settings.json）。</summary>
public sealed class ClipboardSettings
{
    /// <summary>全局唤起剪贴板窗口的组合键。</summary>
    public string Hotkey { get; set; } = "Ctrl+Space";

    /// <summary>关闭主窗口时隐藏到托盘而不退出。</summary>
    public bool MinimizeToTray { get; set; } = true;

    public bool AutoStartWithWindows { get; set; }

    /// <summary>启动时自动检查更新。</summary>
    public bool AutoCheckUpdates { get; set; } = true;
}
