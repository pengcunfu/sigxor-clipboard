using System.IO;
using SigXorClipboard.Models;
using SigXorClipboard.Services;

namespace SigXorClipboard.Tests;

/// <summary>设置规整、持久化与旧配置导入。</summary>
public sealed class SettingsServiceTests
{
    private static string NewTempDirectory()
    {
        string dir = Path.Combine(Path.GetTempPath(), "SigXorClipboardTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void NormalizeFallsBackToDefaultForInvalidHotkey()
    {
        var settings = new ClipboardSettings { Hotkey = "not-a-hotkey" };

        SettingsService.Normalize(settings);

        Assert.Equal("Ctrl+Space", settings.Hotkey);
    }

    [Fact]
    public void NormalizeCanonicalizesValidHotkey()
    {
        var settings = new ClipboardSettings { Hotkey = "alt+shift+c" };

        SettingsService.Normalize(settings);

        Assert.Equal("Alt+Shift+C", settings.Hotkey);
    }

    [Fact]
    public void SaveAndReloadRoundTripsSettings()
    {
        string dir = NewTempDirectory();
        try
        {
            string path = Path.Combine(dir, "settings.json");
            var service = new SettingsService(path);
            service.UpdateHotkey("Ctrl+Alt+V");
            service.UpdateGeneral(minimizeToTray: false, autoStartWithWindows: true, autoCheckUpdates: false);

            var reloaded = new SettingsService(path);
            Assert.Equal("Ctrl+Alt+V", reloaded.Current.Hotkey);
            Assert.False(reloaded.Current.MinimizeToTray);
            Assert.True(reloaded.Current.AutoStartWithWindows);
            Assert.False(reloaded.Current.AutoCheckUpdates);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void NormalizeKeepsDefaultAutoCheckUpdatesForOldSettings()
    {
        var settings = new ClipboardSettings();

        SettingsService.Normalize(settings);

        Assert.True(settings.AutoCheckUpdates);
    }

    [Fact]
    public void FirstLaunchImportsLegacyDevEnvHotkeyAndClipboardAutostart()
    {
        string dir = NewTempDirectory();
        try
        {
            string dataJson = Path.Combine(dir, "data.json");
            File.WriteAllText(dataJson, """
                { "Config": { "ClipboardHotkey": "Ctrl+Shift+V" } }
                """);

            string legacyConfig = Path.Combine(dir, "config.json");
            File.WriteAllText(legacyConfig, """
                {
                  "hotkey_modifiers": ["ctrl", "alt"],
                  "hotkey_key": "v",
                  "autostart": true
                }
                """);

            string settingsPath = Path.Combine(dir, "settings.json");
            var service = new SettingsService(settingsPath, dataJson, legacyConfig);

            Assert.Equal("Ctrl+Shift+V", service.Current.Hotkey);
            Assert.True(service.Current.AutoStartWithWindows);
            Assert.True(File.Exists(settingsPath));

            // 导入只发生一次：旧配置后来变了也不影响已落盘的设置
            File.WriteAllText(dataJson, """{ "Config": { "ClipboardHotkey": "Ctrl+Alt+Z" } }""");
            var reloaded = new SettingsService(settingsPath, dataJson, legacyConfig);
            Assert.Equal("Ctrl+Shift+V", reloaded.Current.Hotkey);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
