using System.IO;
using SigxorClipboard.Models;
using SigxorClipboard.Services;

namespace SigxorClipboard.Tests;

/// <summary>设置规整、持久化与旧配置导入。</summary>
public sealed class SettingsServiceTests
{
    private static string NewTempDirectory()
    {
        string dir = Path.Combine(Path.GetTempPath(), "SigxorClipboardTests", Guid.NewGuid().ToString("N"));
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

    [Fact]
    public void FirstLaunchImportsSettingsFromRenamedProductDirectory()
    {
        string dir = NewTempDirectory();
        try
        {
            string oldSettings = Path.Combine(dir, "old", "settings.json");
            Directory.CreateDirectory(Path.GetDirectoryName(oldSettings)!);
            File.WriteAllText(oldSettings, """
                {
                  "hotkey": "Ctrl+Alt+V",
                  "minimizeToTray": false,
                  "autoStartWithWindows": true,
                  "autoCheckUpdates": false
                }
                """);

            string settingsPath = Path.Combine(dir, "new", "settings.json");
            var service = new SettingsService(settingsPath, oldSettings, null, []);

            Assert.Equal("Ctrl+Alt+V", service.Current.Hotkey);
            Assert.False(service.Current.MinimizeToTray);
            Assert.True(service.Current.AutoStartWithWindows);
            Assert.False(service.Current.AutoCheckUpdates);
            Assert.True(File.Exists(settingsPath));
            Assert.True(File.Exists(oldSettings));

            // 导入只发生一次：旧设置后来变了也不影响已落盘的设置
            File.WriteAllText(oldSettings, """{ "hotkey": "Ctrl+Alt+Z" }""");
            var reloaded = new SettingsService(settingsPath, oldSettings, null, []);
            Assert.Equal("Ctrl+Alt+V", reloaded.Current.Hotkey);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
