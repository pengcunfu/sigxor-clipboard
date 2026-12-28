using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using SigXorClipboard.Infrastructure;
using SigXorClipboard.Models;

namespace SigXorClipboard.Services;

/// <summary>
/// 剪贴板历史业务入口：查询、复制回系统剪贴板、删除、清空、导出与捕获落库。
/// </summary>
public sealed class ClipboardService : IDisposable
{
    public ClipboardService()
    {
        // 必须先迁移旧数据，再打开历史库；否则新位置会先建成空库，旧库因目标已存在而不再迁移。
        AppPaths.MigrateLegacyData();
        History = new HistoryService();
    }

    /// <summary>底层历史服务：剪贴板监听捕获到新内容时直接写入。</summary>
    public HistoryService History { get; }

    public IReadOnlyList<ClipboardEntryView> GetEntries(string? search = null, string? type = null)
    {
        History.ReloadView(new HistoryQuery(
            SinceTimestamp: HistoryService.RetentionCutoff(),
            Search: search,
            Type: type));
        return History.Entries.Select(MapEntry).ToList();
    }

    /// <summary>保留窗口内的统计，供状态栏展示。</summary>
    public ClipboardStatsView GetStats() => History.GetStats();

    /// <summary>删除一条记录；返回是否找到并删除。</summary>
    public string? Delete(long id)
    {
        var entry = FindEntry(id);
        if (entry is null)
            return "记录不存在";
        History.Delete(entry);
        return null;
    }

    public int Clear(string mode = "all", string? type = null) => History.ClearByRange(mode, type);

    /// <summary>
    /// 把一条历史重新写入系统剪贴板。成功返回 null，失败返回错误信息。
    /// 复制即把该条移动到历史最前（更新时间戳），不产生重复副本。
    /// </summary>
    public string? Paste(long id)
    {
        var entry = FindEntry(id);
        if (entry is null)
            return "记录不存在";

        string? imagePath = entry.IsImage ? ResolveImagePath(entry.ImagePath) : null;
        if (entry.IsImage && imagePath is null)
            return "图片文件不存在";
        if (!entry.IsImage && string.IsNullOrEmpty(entry.Text))
            return "空文本";

        // 先通知监听器忽略本次写入触发的剪贴板变化，避免把同一内容再记成新条目。
        SelfWriteStarting?.Invoke();

        if (entry.IsImage)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(imagePath!);
                bitmap.EndInit();
                bitmap.Freeze();
                Clipboard.SetImage(bitmap);
            }
            catch (Exception ex)
            {
                return $"写入剪贴板失败：{ex.Message}";
            }
        }
        else
        {
            try
            {
                Clipboard.SetText(entry.Text!);
            }
            catch (Exception ex)
            {
                return $"写入剪贴板失败：{ex.Message}";
            }
        }

        History.Touch(entry);
        return null;
    }

    /// <summary>
    /// 本程序即将把历史条目写回系统剪贴板时触发。
    /// 宿主借此让 <see cref="Infrastructure.ClipboardWatcher"/> 忽略这次自身写入。
    /// </summary>
    public event Action? SelfWriteStarting;

    public string DefaultExportFileName => $"clipboard_history_{DateTime.Now:yyyyMMdd_HHmmss}.txt";

    /// <summary>把当前可见窗口内的文本历史导出到指定文件。成功返回 null，失败返回错误信息。</summary>
    public string? ExportTo(string path)
    {
        History.ReloadView(History.GetCurrentQuery());
        try
        {
            using var writer = new StreamWriter(path);
            foreach (var entry in History.Entries)
            {
                if (!entry.IsImage && !string.IsNullOrEmpty(entry.Text))
                    writer.WriteLine(entry.Text);
                writer.WriteLine();
            }
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public string? CaptureText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "空文本";

        History.Insert(new ClipboardEntry
        {
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Type = "text",
            Text = text,
        });
        return null;
    }

    /// <summary>图片条目落盘（剪贴板监听捕获到图片时由宿主调用）。</summary>
    public string? CaptureImage(byte[] pngBytes)
    {
        try
        {
            string dir = AppPaths.ImagesDirectory;
            Directory.CreateDirectory(dir);
            string fileName = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
            File.WriteAllBytes(Path.Combine(dir, fileName), pngBytes);
            History.Insert(new ClipboardEntry
            {
                Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Type = "image",
                ImagePath = fileName,
            });
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private ClipboardEntry? FindEntry(long id)
    {
        var entry = History.Entries.FirstOrDefault(e => e.Id == id);
        if (entry is not null)
            return entry;
        History.ReloadView(new HistoryQuery());
        return History.Entries.FirstOrDefault(e => e.Id == id);
    }

    public static string? ResolveImagePath(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return null;
        string resolved = AppPaths.ResolveImagePath(imagePath);
        return File.Exists(resolved) ? resolved : null;
    }

    private static ClipboardEntryView MapEntry(ClipboardEntry e)
    {
        string? fullPath = e.IsImage ? ResolveImagePath(e.ImagePath) : null;
        long? bytes = null;
        int? width = null;
        int? height = null;
        if (fullPath is not null)
        {
            var info = ReadImageInfo(fullPath);
            bytes = info.Bytes;
            width = info.Width;
            height = info.Height;
        }

        return new ClipboardEntryView
        {
            Id = e.Id,
            Timestamp = e.Timestamp,
            Type = e.Type,
            Text = e.Text,
            ImagePath = e.ImagePath,
            ImageFullPath = fullPath,
            ImageBytes = bytes,
            ImageWidth = width,
            ImageHeight = height,
            DisplayText = e.DisplayText,
            IsImage = e.IsImage,
        };
    }

    private readonly record struct ImageFileInfo(long Bytes, int? Width, int? Height);

    // 列表每隔 1.5 秒轮询一次，图片文件内容不会变化，按绝对路径缓存大小与尺寸。
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ImageFileInfo> ImageInfoCache =
        new(StringComparer.OrdinalIgnoreCase);

    private static ImageFileInfo ReadImageInfo(string fullPath)
    {
        if (ImageInfoCache.TryGetValue(fullPath, out var cached))
            return cached;

        var file = new FileInfo(fullPath);
        if (!file.Exists)
            return new ImageFileInfo(0, null, null);

        var (width, height) = ImageMetadata.ReadSize(fullPath);
        var info = new ImageFileInfo(file.Length, width, height);
        ImageInfoCache.TryAdd(fullPath, info);
        return info;
    }

    public void Dispose() => History.Dispose();
}
