using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using SigxorClipboard.Infrastructure;
using SigxorClipboard.Models;

namespace SigxorClipboard.Services;

/// <summary>设置读写服务（文档\FNSoftware\SigxorClipboard\settings.json）。</summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly object _lock = new();
    private readonly string _settingsPath;
    private readonly string? _legacyProductSettingsPath;
    private readonly string? _legacyDevEnvDataJsonPath;
    private readonly string?[] _legacyClipboardConfigPaths;
    private ClipboardSettings? _current;

    public SettingsService()
        : this(
            AppPaths.SettingsPath,
            AppPaths.LegacyProductSettingsPath,
            AppPaths.LegacyDevEnvDataJsonPath,
            [
                Path.Combine(AppPaths.LegacyDevEnvClipboardDirectory, "config.json"),
                Path.Combine(AppPaths.LegacyClipboardDirectory, "config.json"),
            ])
    {
    }

    /// <summary>指定设置文件与旧配置路径（测试用，传 null 跳过导入）。</summary>
    public SettingsService(
        string settingsPath,
        string? legacyDevEnvDataJsonPath = null,
        params string?[] legacyClipboardConfigPaths)
        : this(settingsPath, null, legacyDevEnvDataJsonPath, legacyClipboardConfigPaths)
    {
    }

    /// <summary>指定设置文件、改名前设置文件与更早的旧配置路径（测试用，传 null 跳过对应导入）。</summary>
    public SettingsService(
        string settingsPath,
        string? legacyProductSettingsPath,
        string? legacyDevEnvDataJsonPath,
        string?[] legacyClipboardConfigPaths)
    {
        _settingsPath = settingsPath;
        _legacyProductSettingsPath = legacyProductSettingsPath;
        _legacyDevEnvDataJsonPath = legacyDevEnvDataJsonPath;
        _legacyClipboardConfigPaths = legacyClipboardConfigPaths ?? [];
    }

    public event EventHandler? Changed;

    public ClipboardSettings Current
    {
        get
        {
            lock (_lock)
            {
                if (_current is not null) return _current;

                if (File.Exists(_settingsPath))
                {
                    try
                    {
                        string json = File.ReadAllText(_settingsPath);
                        _current = JsonSerializer.Deserialize<ClipboardSettings>(json, ReadOptions);
                    }
                    catch
                    {
                        // 设置损坏时回退默认值
                    }
                }

                bool importedLegacy = false;
                if (_current is null)
                {
                    _current = new ClipboardSettings();
                    // 优先读取改名前的设置（原 SigXorClipboard）；没有时再回退到更早的 DevEnv / 旧剪贴板配置
                    if (LegacySettingsImporter.TryReadProductSettings(_legacyProductSettingsPath, _current))
                    {
                        importedLegacy = true;
                    }
                    else
                    {
                        LegacySettingsImporter.LegacyValues legacy =
                            LegacySettingsImporter.Read(_legacyDevEnvDataJsonPath, _legacyClipboardConfigPaths);
                        if (!string.IsNullOrWhiteSpace(legacy.Hotkey))
                        {
                            _current.Hotkey = legacy.Hotkey;
                            importedLegacy = true;
                        }
                        if (legacy.Autostart is bool autostart)
                        {
                            _current.AutoStartWithWindows = autostart;
                            importedLegacy = true;
                        }
                    }
                }

                Normalize(_current);
                // 旧配置只导入一次：落盘后后续启动不再读取 DevEnv 的配置
                if (importedLegacy && !File.Exists(_settingsPath))
                {
                    try { PersistLocked(_current); } catch { /* 写入失败时下次再导入 */ }
                }
                return _current;
            }
        }
    }

    /// <summary>把设置规整到合法值（损坏值回退默认）。纯函数，供单元测试。</summary>
    public static void Normalize(ClipboardSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (HotkeyParser.TryParse(settings.Hotkey, out HotkeyGesture gesture)
            && HotkeyValidator.Validate(gesture).IsValid)
        {
            settings.Hotkey = HotkeyParser.FormatCanonical(gesture);
        }
        else
        {
            settings.Hotkey = "Ctrl+Space";
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            if (_current is null) return;
            PersistLocked(_current);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void PersistLocked(ClipboardSettings settings)
    {
        Normalize(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
        string json = JsonSerializer.Serialize(settings, WriteOptions);
        string temp = _settingsPath + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, _settingsPath, overwrite: true);
    }

    public void UpdateHotkey(string hotkey)
    {
        Current.Hotkey = hotkey;
        Save();
    }

    public void UpdateGeneral(bool minimizeToTray, bool autoStartWithWindows, bool? autoCheckUpdates = null)
    {
        Current.MinimizeToTray = minimizeToTray;
        Current.AutoStartWithWindows = autoStartWithWindows;
        if (autoCheckUpdates is bool auto)
            Current.AutoCheckUpdates = auto;
        Save();
    }
}
