using System.Globalization;
using System.IO;
using System.Text;
using SigxorClipboard.Models;

namespace SigxorClipboard.Services;

/// <summary>单条历史记录的「另存为」：图片复制原始 PNG 文件，文本写出 UTF-8 文本文件。</summary>
public static class EntrySaver
{
    private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss";
    private const string FileTimestampFormat = "yyyyMMdd_HHmmss";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>另存为对话框的默认文件名：图片沿用原文件名，文本按记录时间生成。</summary>
    public static string DefaultFileName(ClipboardEntryView entry)
    {
        if (entry.IsImage)
        {
            string name = Path.GetFileName(entry.ImagePath ?? string.Empty);
            return string.IsNullOrWhiteSpace(name) ? $"image_{NowStamp()}.png" : name;
        }

        return $"clipboard_text_{TimestampStamp(entry.Timestamp)}.txt";
    }

    /// <summary>把一条记录另存到指定路径。成功返回 null，失败返回错误信息。</summary>
    public static string? Save(ClipboardEntryView entry, string targetPath)
    {
        try
        {
            if (entry.IsImage)
            {
                if (string.IsNullOrWhiteSpace(entry.ImageFullPath) || !File.Exists(entry.ImageFullPath))
                    return "图片文件不存在";

                string source = Path.GetFullPath(entry.ImageFullPath);
                string target = Path.GetFullPath(targetPath);
                if (!string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
                    File.Copy(source, target, overwrite: true);
                return null;
            }

            File.WriteAllText(targetPath, entry.Text ?? string.Empty, Utf8NoBom);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private static string TimestampStamp(string? timestamp)
    {
        if (DateTime.TryParseExact(
                timestamp,
                TimestampFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime parsed))
        {
            return parsed.ToString(FileTimestampFormat, CultureInfo.InvariantCulture);
        }

        return NowStamp();
    }

    private static string NowStamp() => DateTime.Now.ToString(FileTimestampFormat, CultureInfo.InvariantCulture);
}
