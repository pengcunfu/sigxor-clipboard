using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Resources;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using SigXorClipboard.Infrastructure;
using SigXorClipboard.Services;
using SigXorClipboard.Views;

namespace SigXorClipboard;

/// <summary>
/// 应用入口：托盘、全局热键、剪贴板监视与历史窗口都在这里装配。
/// 关闭主窗口默认只是隐藏（进托盘），只有显式退出或关闭「最小化到托盘」才真正退出。
/// </summary>
public partial class App : Application
{
    private HwndSource? _hotkeySource;
    private HwndSourceHook? _hotkeyHook;
    private GlobalHotkeyService? _hotkey;
    private TrayIconHost? _tray;
    private SettingsService? _settings;
    private ClipboardService? _clipboard;
    private ClipboardWatcher? _watcher;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        // 更新/回滚助手模式：作为独立进程运行（旧 exe 的第二个实例），
        // 不创建托盘与窗口，也不抢单实例锁，避免与正在运行的主进程冲突。
        if (e.Args.Length > 0 && string.Equals(e.Args[0], "--updater", StringComparison.OrdinalIgnoreCase))
        {
            int code = Updater.Run(e.Args.Skip(1).ToArray());
            Shutdown(code);
            Environment.Exit(code);
            return;
        }

        base.OnStartup(e);
        StartupHooks.ParseArgs(e.Args);

        DispatcherUnhandledException += (_, args) =>
        {
            CrashLog.Write(args.Exception, "Dispatcher");
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            CrashLog.Write(args.ExceptionObject as Exception, "AppDomain");
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            CrashLog.Write(args.Exception, "Task");
            args.SetObserved();
        };

        if (!SingleInstance.TryStartAsPrimary())
        {
            Shutdown();
            return;
        }

        AppPaths.EnsureCreated();
        _settings = new SettingsService();
        SettingsService.Normalize(_settings.Current);

        if (_settings.Current.AutoStartWithWindows)
        {
            try { AutostartHelper.Set(true); } catch { /* 注册表不可写时忽略 */ }
        }

        _clipboard = new ClipboardService();

        HotkeyCaptureState.Changed += OnHotkeyCaptureChanged;
        EnsureHotkeyHost();

        _watcher = new ClipboardWatcher(_hotkeySource);
        _watcher.Captured += OnClipboardCaptured;
        // 复制历史条目时写回剪贴板，让监听器忽略这一次自身写入，避免重复记录。
        _clipboard.SelfWriteStarting += () => _watcher?.IgnoreNextCapture();

        _tray = new TrayIconHost("燧岚剪贴板", LoadTrayIcon());
        _tray.MainWindowRequested += () => Dispatcher.InvokeAsync(ShowMainWindow);
        _tray.SettingsRequested += () => Dispatcher.InvokeAsync(ShowSettings);
        _tray.UpdateRequested += () => Dispatcher.BeginInvoke(new Action(() => _ = CheckUpdatesManuallyAsync()));
        _tray.ExitRequested += () => Dispatcher.InvokeAsync(ExitApp);

        SingleInstance.StartActivateListener(Dispatcher, ShowMainWindow);
        ApplyHotkey(notify: true);

        // 通知更新器看门狗：本次启动已成功完成初始化（标记出现才不会被自动回滚）
        Updater.NotifyStartupReady();
        NotifyStartupHooks();

        bool silent = e.Args.Any(a =>
            string.Equals(a, AutostartHelper.SilentArgument, StringComparison.OrdinalIgnoreCase));
        if (!silent)
            ShowMainWindow();

        if (_settings.Current.AutoCheckUpdates)
            _ = RunAutoUpdateCheckAsync();
    }

    #region 更新

    /// <summary>更新/回滚重启后通过托盘气泡提示结果。</summary>
    private void NotifyStartupHooks()
    {
        if (!string.IsNullOrEmpty(StartupHooks.UpdatedTo))
            ShowBalloon("已更新", $"燧岚剪贴板已更新到 v{StartupHooks.UpdatedTo}。");
        else if (!string.IsNullOrEmpty(StartupHooks.RolledBackFrom))
            ShowBalloon(
                "更新已回滚",
                $"新版本 v{StartupHooks.RolledBackFrom} 启动失败，已回滚到 v{StartupHooks.RolledBackTo}。",
                Forms.ToolTipIcon.Warning);
        else if (StartupHooks.ManualRollback)
            ShowBalloon("已回滚", "已恢复到上一版本。", Forms.ToolTipIcon.Warning);
    }

    /// <summary>启动后延迟静默检查更新：有新版本才提示，已是最新或检查失败都不打扰。</summary>
    private async Task RunAutoUpdateCheckAsync()
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5));
            if (_exiting)
                return;
            Window? owner = _mainWindow is { IsVisible: true } ? _mainWindow : null;
            await UpdateService.CheckAndApplyAsync(silent: true, owner);
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "AutoUpdateCheck");
        }
    }

    private Task CheckUpdatesManuallyAsync()
    {
        if (_exiting)
            return Task.CompletedTask;
        Window? owner = _mainWindow is { IsVisible: true } ? _mainWindow : null;
        return UpdateService.CheckAndApplyAsync(silent: false, owner);
    }

    #endregion

    #region 全局热键

    private void EnsureHotkeyHost()
    {
        if (_hotkeySource is not null)
            return;

        // 仅用于 RegisterHotKey 与剪贴板监听的消息窗口（HWND_MESSAGE），不承载任何界面。
        _hotkeySource = new HwndSource(new HwndSourceParameters("SigXorClipboardHotkeyHost")
        {
            ParentWindow = new IntPtr(-3), // HWND_MESSAGE
            WindowStyle = 0,
            Width = 0,
            Height = 0,
        });
        _hotkey = new GlobalHotkeyService(_hotkeySource.Handle);
        _hotkey.Pressed += () => Dispatcher.BeginInvoke(new Action(ShowMainWindow));
        _hotkeyHook = (IntPtr _, int msg, IntPtr wParam, IntPtr _, ref bool handled) =>
        {
            if (_hotkey!.HandleMessage(msg, wParam))
                handled = true;
            return IntPtr.Zero;
        };
        _hotkeySource.AddHook(_hotkeyHook);
    }

    private bool ApplyHotkey(string? hotkey, bool notify)
    {
        if (_hotkey is null)
            return false;
        bool ok = _hotkey.Apply(hotkey);
        if (!ok && notify)
        {
            ShowBalloon(
                "燧岚剪贴板",
                $"快捷键 {hotkey} 注册失败，可能已被其它程序占用或格式无效。可在托盘菜单「设置」中更换。",
                Forms.ToolTipIcon.Warning);
        }
        return ok;
    }

    private void ApplyHotkey(bool notify) => ApplyHotkey(_settings?.Current.Hotkey, notify);

    /// <summary>录制快捷键期间挂起全局热键；结束后恢复。</summary>
    private void OnHotkeyCaptureChanged(bool capturing)
    {
        void Apply()
        {
            if (capturing)
            {
                _hotkey?.Suspend();
                return;
            }

            _hotkey?.Resume();
            ApplyHotkey(notify: false);
        }

        if (Dispatcher.CheckAccess())
            Apply();
        else
            Dispatcher.BeginInvoke(new Action(Apply));
    }

    #endregion

    public void ShowMainWindow()
    {
        if (_exiting || _settings is null || _clipboard is null)
            return;

        if (_mainWindow is null)
        {
            _mainWindow = new MainWindow(_settings, _clipboard);
            _mainWindow.CloseRequested += ExitApp;
            _mainWindow.SettingsRequested += ShowSettings;
        }

        try
        {
            _mainWindow.ShowAndActivate();
        }
        catch (Exception ex)
        {
            CrashLog.Write(ex, "ShowMainWindow");
        }
    }

    private void ShowSettings()
    {
        if (_exiting || _settings is null)
            return;
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var dialog = new SettingsWindow(_settings, hotkey => ApplyHotkey(hotkey, notify: false));
        _settingsWindow = dialog;
        if (_mainWindow is { IsVisible: true })
            dialog.Owner = _mainWindow;
        try
        {
            dialog.ShowDialog();
        }
        finally
        {
            _settingsWindow = null;
            ApplyHotkey(notify: false);
        }
    }

    private void OnClipboardCaptured(ClipboardCapture capture)
    {
        try
        {
            if (capture.Kind == "text")
                _ = _clipboard?.CaptureText(capture.Text ?? string.Empty);
            else if (capture.PngBytes is not null)
                _ = _clipboard?.CaptureImage(capture.PngBytes);
        }
        catch
        {
            // 写库失败不影响剪贴板监听主流程
        }
    }

    private void ShowBalloon(string title, string message, Forms.ToolTipIcon icon = Forms.ToolTipIcon.Info)
    {
        if (Dispatcher.CheckAccess())
            _tray?.ShowBalloon(title, message, icon);
        else
            Dispatcher.BeginInvoke(new Action(() => _tray?.ShowBalloon(title, message, icon)));
    }

    /// <summary>请求主进程干净退出（供更新器替换 exe 前调用）。</summary>
    public void RequestExit()
    {
        if (Dispatcher.CheckAccess())
            ExitApp();
        else
            Dispatcher.BeginInvoke(new Action(ExitApp));
    }

    private void ExitApp()
    {
        if (_exiting)
            return;
        _exiting = true;

        HotkeyCaptureState.Changed -= OnHotkeyCaptureChanged;
        try { _watcher?.Dispose(); } catch (Exception ex) { CrashLog.Write(ex, "ExitApp.Watcher"); }
        _watcher = null;
        try { _hotkey?.Dispose(); } catch (Exception ex) { CrashLog.Write(ex, "ExitApp.Hotkey"); }
        try { _hotkeySource?.Dispose(); } catch { }
        _hotkey = null;
        _hotkeySource = null;
        try { _tray?.Dispose(); } catch (Exception ex) { CrashLog.Write(ex, "ExitApp.Tray"); }
        _tray = null;
        try { _clipboard?.Dispose(); } catch (Exception ex) { CrashLog.Write(ex, "ExitApp.Clipboard"); }
        _clipboard = null;
        SingleInstance.Dispose();

        if (_mainWindow is not null)
        {
            _mainWindow.AllowClose = true;
            try { _mainWindow.Close(); } catch { }
            _mainWindow = null;
        }

        try { Shutdown(); } catch { }
        // 个别 COM / SQLite 释放会让 WPF 清理滞留；用户要求退出时进程必须真正退出。
        Environment.Exit(0);
    }

    private static System.Drawing.Icon? LoadTrayIcon()
    {
        // 优先按托盘小图标尺寸（16px）读取内嵌 ico，避免系统把 32px 帧缩放发糊。
        try
        {
            StreamResourceInfo? resource = GetResourceStream(new Uri("pack://application:,,,/Resources/icon.ico"));
            if (resource is not null)
            {
                using Stream stream = resource.Stream;
                return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
            }
        }
        catch
        {
            // 读取资源失败时回退到 exe 图标
        }

        try
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                return System.Drawing.Icon.ExtractAssociatedIcon(exe);
        }
        catch
        {
            // 回退到系统默认图标
        }
        return null;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (!_exiting)
        {
            HotkeyCaptureState.Changed -= OnHotkeyCaptureChanged;
            try { _watcher?.Dispose(); } catch { }
            try { _hotkey?.Dispose(); } catch { }
            try { _hotkeySource?.Dispose(); } catch { }
            try { _tray?.Dispose(); } catch { }
            try { _clipboard?.Dispose(); } catch { }
            SingleInstance.Dispose();
        }
        base.OnExit(e);
    }
}
