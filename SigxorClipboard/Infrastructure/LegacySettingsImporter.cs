using System.IO;
using System.Text.Json;
using SigxorClipboard.Models;
using SigxorClipboard.Services;

namespace SigxorClipboard.Infrastructure;

/// <summary>首次启动时从改名前的设置、DevEnv / 旧版剪贴板配置导入设置。</summary>
public static class LegacySettingsImporter
{
    public sealed record LegacyValues(string? Hotkey, bool? Autostart);

    private static readonly JsonSerializerOptions ProductReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>读取改名前（原 SigXorClipboard）的 settings.json；失败或文件不存在返回 false。</summary>
    public static bool TryReadProductSettings(string? settingsPath, ClipboardSettings target)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(settingsPath) || !File.Exists(settingsPath))
                return false;

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(settingsPath));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return false;

            ClipboardSettings? legacy = document.RootElement.Deserialize<ClipboardSettings>(ProductReadOptions);
            if (legacy is null)
                return false;

            target.Hotkey = legacy.Hotkey;
            target.MinimizeToTray = legacy.MinimizeToTray;
            target.AutoStartWithWindows = legacy.AutoStartWithWindows;
            target.AutoCheckUpdates = legacy.AutoCheckUpdates;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 读取旧配置：优先 DevEnv data.json 的 Config.ClipboardHotkey，
    /// 回退到旧剪贴板 config.json 的 hotkey_modifiers + hotkey_key；
    /// 开机自启只从旧 config.json 的 autostart 读取。
    /// </summary>
    public static LegacyValues Read(string? devEnvDataJsonPath, params string?[] legacyClipboardConfigPaths)
    {
        string? hotkey = ReadDevEnvHotkey(devEnvDataJsonPath);
        bool? autostart = null;

        foreach (string? configPath in legacyClipboardConfigPaths)
        {
            if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
                continue;

            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(configPath));
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    continue;

                if (hotkey is null && TryGetProperty(document.RootElement, "hotkey_modifiers", out JsonElement modifiers)
                    && modifiers.ValueKind == JsonValueKind.Array
                    && TryGetProperty(document.RootElement, "hotkey_key", out JsonElement key)
                    && key.ValueKind == JsonValueKind.String)
                {
                    var names = new List<string>();
                    foreach (JsonElement item in modifiers.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                            names.Add(item.GetString()!);
                    }
                    hotkey = BuildHotkey(names, key.GetString());
                }

                if (autostart is null
                    && TryGetProperty(document.RootElement, "autostart", out JsonElement auto)
                    && (auto.ValueKind == JsonValueKind.True || auto.ValueKind == JsonValueKind.False))
                {
                    autostart = auto.GetBoolean();
                }
            }
            catch
            {
                // 旧配置损坏时忽略，继续尝试下一个来源
            }
        }

        return new LegacyValues(hotkey, autostart);
    }

    private static string? ReadDevEnvHotkey(string? dataJsonPath)
    {
        if (string.IsNullOrWhiteSpace(dataJsonPath) || !File.Exists(dataJsonPath))
            return null;

        try
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(dataJsonPath));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return null;
            if (!TryGetProperty(document.RootElement, "Config", out JsonElement config)
                || config.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            if (!TryGetProperty(config, "ClipboardHotkey", out JsonElement hotkey)
                || hotkey.ValueKind != JsonValueKind.String)
            {
                return null;
            }
            string? value = hotkey.GetString();
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
        catch
        {
            return null;
        }
    }

    private static string? BuildHotkey(IEnumerable<string> modifiers, string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        var parts = new List<string>();
        foreach (string modifier in modifiers)
        {
            string? normalized = modifier.Trim().ToLowerInvariant() switch
            {
                "ctrl" or "control" => "Ctrl",
                "alt" => "Alt",
                "shift" => "Shift",
                "win" or "windows" or "win key" => "Win",
                _ => null,
            };
            if (normalized is not null && !parts.Contains(normalized))
                parts.Add(normalized);
        }

        parts.Add(key.Trim());
        string text = string.Join('+', parts);
        return HotkeyParser.TryParse(text, out HotkeyGesture gesture)
            ? HotkeyParser.FormatCanonical(gesture)
            : null;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.TryGetProperty(name, out value))
            return true;
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }
}
