using System.IO;
using SigxorClipboard.Infrastructure;

namespace SigxorClipboard.Tests;

public sealed class LegacySettingsImporterTests
{
    private static string NewTempDirectory()
    {
        string dir = Path.Combine(Path.GetTempPath(), "SigxorClipboardTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void ReadsHotkeyFromLegacyClipboardConfig()
    {
        string dir = NewTempDirectory();
        try
        {
            string config = Path.Combine(dir, "config.json");
            File.WriteAllText(config, """
                {
                  "hotkey_modifiers": ["ctrl", "alt"],
                  "hotkey_key": "space",
                  "autostart": true
                }
                """);

            LegacySettingsImporter.LegacyValues values =
                LegacySettingsImporter.Read(Path.Combine(dir, "missing.json"), config);

            Assert.Equal("Ctrl+Alt+Space", values.Hotkey);
            Assert.True(values.Autostart);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void DevEnvDataJsonTakesPriorityOverClipboardConfigHotkey()
    {
        string dir = NewTempDirectory();
        try
        {
            string dataJson = Path.Combine(dir, "data.json");
            File.WriteAllText(dataJson, """{ "Config": { "ClipboardHotkey": "Ctrl+Shift+C" } }""");

            string config = Path.Combine(dir, "config.json");
            File.WriteAllText(config, """
                { "hotkey_modifiers": ["alt"], "hotkey_key": "space", "autostart": false }
                """);

            LegacySettingsImporter.LegacyValues values =
                LegacySettingsImporter.Read(dataJson, config);

            Assert.Equal("Ctrl+Shift+C", values.Hotkey);
            Assert.False(values.Autostart);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void IgnoresMissingOrBrokenFiles()
    {
        string dir = NewTempDirectory();
        try
        {
            string broken = Path.Combine(dir, "broken.json");
            File.WriteAllText(broken, "{ not json");

            LegacySettingsImporter.LegacyValues values =
                LegacySettingsImporter.Read(broken, broken, Path.Combine(dir, "missing.json"));

            Assert.Null(values.Hotkey);
            Assert.Null(values.Autostart);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
