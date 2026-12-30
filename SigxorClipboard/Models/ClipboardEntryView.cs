using System.Globalization;
using System.IO;

namespace SigxorClipboard.Models;

/// <summary>剪贴板历史一条的界面视图（在持久化模型上补齐图片绝对路径、大小与像素尺寸）。</summary>
public sealed class ClipboardEntryView
{
    public required long Id { get; init; }
    public required string Timestamp { get; init; }
    public required string Type { get; init; }
    public string? Text { get; init; }
    public string? ImagePath { get; init; }

    /// <summary>图片在磁盘上的绝对路径（界面直接绑定图片控件），非图片为 null。</summary>
    public string? ImageFullPath { get; init; }
    /// <summary>图片文件大小（字节），非图片或文件缺失为 null。</summary>
    public long? ImageBytes { get; init; }
    /// <summary>图片像素宽度，读取失败为 null。</summary>
    public int? ImageWidth { get; init; }
    /// <summary>图片像素高度，读取失败为 null。</summary>
    public int? ImageHeight { get; init; }
    public string DisplayText { get; init; } = string.Empty;
    public bool IsImage { get; init; }

    /// <summary>列表第二行的摘要文本。</summary>
    public string PreviewText => IsImage
        ? $"[图片] {ImageFileName} · {ImageDimensionText} · {ImageSizeText}"
        : string.Join(' ', (Text ?? string.Empty).Split(
            [' ', '\t', '\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries));

    public string TypeText => IsImage ? "图片" : "文本";

    public string ImageDimensionText => ImageWidth is > 0 && ImageHeight is > 0
        ? $"{ImageWidth} × {ImageHeight}"
        : "尺寸未知";

    public string ImageSizeText => ImageBytes is > 0 ? FormatBytes(ImageBytes.Value) : "大小未知";

    public string ImageFileName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ImagePath))
                return "未知";
            string name = Path.GetFileName(ImagePath);
            return string.IsNullOrEmpty(name) ? ImagePath : name;
        }
    }

    /// <summary>把字节数格式化为 B / KB / MB / GB，固定 InvariantCulture（测试与显示一致）。</summary>
    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0)
            return "0 B";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        int unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            unit == 0 ? "{0:0} {1}" : "{0:0.0} {1}",
            size,
            units[unit]);
    }
}
