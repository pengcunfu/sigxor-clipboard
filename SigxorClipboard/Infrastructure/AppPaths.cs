using System.IO;

namespace SigxorClipboard.Infrastructure;

/// <summary>应用数据目录：文档\FNSoftware\SigxorClipboard（与 DevEnv / SigXor 同一提供商根目录）。</summary>
public static class AppPaths
{
    public const string VendorName = "FNSoftware";
    public const string ProductName = "SigxorClipboard";

    private static readonly string DocumentsDirectory =
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public static string DataDirectory { get; } = Path.Combine(DocumentsDirectory, VendorName, ProductName);
    public static string ImagesDirectory => Path.Combine(DataDirectory, "clipboard_images");
    public static string SettingsPath => Path.Combine(DataDirectory, "settings.json");
    public static string HistoryDb => Path.Combine(DataDirectory, "clipboard.db");
    public static string CrashLogPath => Path.Combine(DataDirectory, "crash.log");

    /// <summary>标识改名前的应用数据目录（原 SigXorClipboard）：首次启动只读复制，不改动其中文件。</summary>
    public static string LegacyProductDataDirectory { get; } = Path.Combine(
        DocumentsDirectory, VendorName, "SigXorClipboard");

    /// <summary>改名前的设置文件（首次启动只读导入）。</summary>
    public static string LegacyProductSettingsPath { get; } = Path.Combine(
        LegacyProductDataDirectory, "settings.json");

    /// <summary>旧燧岚工具箱的剪贴板数据目录（首次启动只读复制，不修改旧目录）。</summary>
    public static string LegacyDevEnvClipboardDirectory { get; } = Path.Combine(
        DocumentsDirectory, VendorName, "DevEnv", "Clipboard");

    /// <summary>更早的独立剪贴板应用数据目录（首次启动只读复制）。</summary>
    public static string LegacyClipboardDirectory { get; } = Path.Combine(
        DocumentsDirectory, VendorName, "Clipboard");

    public static string LegacyDevEnvDataJsonPath { get; } = Path.Combine(
        DocumentsDirectory, VendorName, "DevEnv", "data.json");

    public static IReadOnlyList<string> LegacyDataDirectories { get; } =
    [
        LegacyProductDataDirectory,
        LegacyDevEnvClipboardDirectory,
        LegacyClipboardDirectory,
    ];

    private static readonly object Sync = new();
    private static bool _ensured;

    public static void EnsureCreated()
    {
        lock (Sync)
        {
            if (_ensured)
                return;
            Directory.CreateDirectory(DataDirectory);
            Directory.CreateDirectory(ImagesDirectory);
            _ensured = true;
        }
    }

    /// <summary>
    /// 首次启动把旧剪贴板数据库与图片复制到新数据目录（目标已存在的文件不覆盖）。
    /// 旧目录保持只读，便于用户自行核对或恢复。
    /// </summary>
    public static void MigrateLegacyData()
    {
        EnsureCreated();
        string dest = DataDirectory;

        string[] fileNames =
        [
            "clipboard.db",
            "clipboard.db-wal",
            "clipboard.db-shm",
            "clipboard_history.json",
        ];

        foreach (string srcRoot in LegacyDataDirectories)
        {
            if (string.Equals(
                    Path.GetFullPath(srcRoot),
                    Path.GetFullPath(dest),
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (string name in fileNames)
            {
                string src = Path.Combine(srcRoot, name);
                string dst = Path.Combine(dest, name);
                if (!File.Exists(src) || File.Exists(dst))
                    continue;
                try
                {
                    File.Copy(src, dst, overwrite: false);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"迁移剪贴板文件失败 {src} -> {dst}: {ex.Message}");
                }
            }

            string srcImages = Path.Combine(srcRoot, "clipboard_images");
            string dstImages = ImagesDirectory;
            if (!Directory.Exists(srcImages))
                continue;

            try
            {
                Directory.CreateDirectory(dstImages);
                foreach (string srcFile in Directory.EnumerateFiles(srcImages))
                {
                    string dstFile = Path.Combine(dstImages, Path.GetFileName(srcFile));
                    if (File.Exists(dstFile))
                        continue;
                    try
                    {
                        File.Copy(srcFile, dstFile, overwrite: false);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"迁移剪贴板图片失败 {srcFile}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"迁移剪贴板图片目录失败 {srcImages}: {ex.Message}");
            }
        }
    }

    /// <summary>解析数据库里保存的图片路径：支持绝对路径、当前图片目录、数据目录与旧数据目录。</summary>
    public static string ResolveImagePath(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return Path.Combine(ImagesDirectory, "unknown.png");

        if (Path.IsPathRooted(stored) && File.Exists(stored))
            return Path.GetFullPath(stored);

        foreach (string baseDir in LegacyDataDirectories.Prepend(DataDirectory).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string direct = Path.Combine(baseDir, stored);
            if (File.Exists(direct))
                return Path.GetFullPath(direct);

            // 绝大多数记录只存文件名，图片位于各数据根下的 clipboard_images/
            string inImages = Path.Combine(baseDir, "clipboard_images", stored);
            if (File.Exists(inImages))
                return Path.GetFullPath(inImages);
        }

        return Path.GetFullPath(Path.Combine(ImagesDirectory, stored));
    }

    /// <summary>把图片绝对路径转成适合入库的相对路径（位于数据目录内时用 / 分隔的相对路径）。</summary>
    public static string ImagePathForStorage(string path)
    {
        string full = Path.GetFullPath(path);
        string data = Path.GetFullPath(DataDirectory);
        if (full.StartsWith(data, StringComparison.OrdinalIgnoreCase))
        {
            string relative = Path.GetRelativePath(data, full);
            return relative.Replace('\\', '/');
        }

        return full;
    }
}
