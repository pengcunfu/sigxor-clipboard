using System.Diagnostics;
using System.Windows;
using SigXorClipboard.Infrastructure;
using SigXorClipboard.Services;

namespace SigXorClipboard.Views;

/// <summary>快捷键与常规设置对话框（查看 / 录制全局热键、托盘与开机自启）。</summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings;
    private readonly Func<string, bool> _applyHotkey;

    public SettingsWindow(SettingsService settings, Func<string, bool> applyHotkey)
    {
        _settings = settings;
        _applyHotkey = applyHotkey;
        InitializeComponent();

        var current = settings.Current;
        HotkeyBox.Hotkey = current.Hotkey;
        MinimizeToTrayBox.IsChecked = current.MinimizeToTray;
        AutoStartBox.IsChecked = current.AutoStartWithWindows;
        AutoCheckUpdatesBox.IsChecked = current.AutoCheckUpdates;
        VersionText.Text = $"SigXorClipboard {VersionInfo.Version}";
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        string hotkey = HotkeyBox.Hotkey;
        if (!HotkeyParser.TryParse(hotkey, out HotkeyGesture gesture)
            || !HotkeyValidator.Validate(gesture).IsValid)
        {
            ShowError("请先录制一个有效的组合键（至少包含 Ctrl、Alt、Win 之一）。");
            return;
        }

        string canonical = HotkeyParser.FormatCanonical(gesture);
        if (!_applyHotkey(canonical))
        {
            ShowError($"快捷键 {canonical} 注册失败，可能已被其它程序占用，请换一个。");
            return;
        }

        bool autoStart = AutoStartBox.IsChecked == true;
        _settings.UpdateHotkey(canonical);
        _settings.UpdateGeneral(
            MinimizeToTrayBox.IsChecked == true,
            autoStart,
            AutoCheckUpdatesBox.IsChecked == true);
        try { AutostartHelper.Set(autoStart); } catch { /* 注册表不可写时忽略 */ }

        DialogResult = true;
    }

    private async void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        CheckUpdateButton.IsEnabled = false;
        CheckUpdateButton.Content = "正在检查…";
        try
        {
            await UpdateService.CheckAndApplyAsync(silent: false, owner: this);
        }
        finally
        {
            CheckUpdateButton.Content = "检查更新";
            CheckUpdateButton.IsEnabled = true;
        }
    }

    private void OnOpenDataDirectoryClick(object sender, RoutedEventArgs e)
    {
        try
        {
            AppPaths.EnsureCreated();
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppPaths.DataDirectory}\"")
            {
                UseShellExecute = true,
            });
        }
        catch
        {
            // 资源管理器不可用时忽略
        }
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        HotkeyBox.CancelCapture();
        DialogResult = false;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
