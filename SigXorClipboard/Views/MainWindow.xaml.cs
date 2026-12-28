using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SigXorClipboard.Infrastructure;
using SigXorClipboard.Services;
using SigXorClipboard.ViewModels;

namespace SigXorClipboard.Views;

/// <summary>燧岚剪贴板主窗口（纯 WPF）：历史列表与详情，关闭默认隐藏到托盘。</summary>
public partial class MainWindow : Window
{
    public const double DefaultWidth = 960;
    public const double DefaultHeight = 680;

    private readonly SettingsService _settings;

    public MainWindow(SettingsService settings, ClipboardService clipboard)
    {
        _settings = settings;
        InitializeComponent();
        Title = $"燧岚剪贴板 v{VersionInfo.Version}";
        Width = DefaultWidth;
        Height = DefaultHeight;
        DataContext = new ClipboardViewModel(clipboard);
        Closed += (_, _) => (DataContext as ClipboardViewModel)?.Dispose();
    }

    /// <summary>用户点击关闭且未设置为隐藏到托盘时触发，由宿主退出进程。</summary>
    public event Action? CloseRequested;

    public event Action? SettingsRequested;

    public bool AllowClose { get; set; }

    private ClipboardViewModel ViewModel => (ClipboardViewModel)DataContext;

    protected override void OnClosing(CancelEventArgs e)
    {
        if (AllowClose)
            return;

        e.Cancel = true;
        if (_settings.Current.MinimizeToTray)
        {
            Hide();
            return;
        }

        CloseRequested?.Invoke();
    }

    public void ShowAndActivate()
    {
        CursorScreen.CenterIfHidden(this, DefaultWidth, DefaultHeight);
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        CursorScreen.ForceForeground(this);
        ViewModel.Reload();
    }

    private void OnClearSearchClick(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        SearchBox.Focus();
    }

    private void OnEntryListRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject) is { } item)
            item.IsSelected = true;
    }

    private void OnEntryDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is ListBox { SelectedItem: not null })
            ViewModel.Paste(null);
    }

    private void OnEntryMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not ContextMenu menu)
            return;
        bool enabled = ViewModel.Selected is not null;
        foreach (MenuItem item in menu.Items.OfType<MenuItem>())
            item.IsEnabled = enabled;
    }

    private void OnEntryCopyClick(object sender, RoutedEventArgs e) => ViewModel.Paste(null);

    private void OnEntrySaveAsClick(object sender, RoutedEventArgs e) => ViewModel.SaveAs(null);

    private void OnEntryDeleteClick(object sender, RoutedEventArgs e) => ViewModel.Delete(null);

    private void OnClearTodayClick(object sender, RoutedEventArgs e) => ViewModel.Clear("today");

    private void OnClearYesterdayClick(object sender, RoutedEventArgs e) => ViewModel.Clear("yesterday");

    private void OnClearDayBeforeClick(object sender, RoutedEventArgs e) => ViewModel.Clear("daybefore");

    private void OnClearAllClick(object sender, RoutedEventArgs e) => ViewModel.Clear("all");

    private void OnExportClick(object sender, RoutedEventArgs e) => ViewModel.Export();

    private void OnRefreshClick(object sender, RoutedEventArgs e) => ViewModel.Reload();

    private void OnSettingsClick(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        new AboutWindow { Owner = this }.ShowDialog();
    }

    private async void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        Window? owner = IsVisible ? this : null;
        await UpdateService.CheckAndApplyAsync(silent: false, owner);
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match)
                return match;
            node = node is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(node)
                : LogicalTreeHelper.GetParent(node);
        }
        return null;
    }
}
