using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using SigxorClipboard.Services;

namespace SigxorClipboard.Views;

/// <summary>关于对话框：应用名称、版本、简介与项目信息。</summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"SigxorClipboard {VersionInfo.Version}";
    }

    private void OnLinkNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // 系统没有默认浏览器时忽略
        }
        e.Handled = true;
    }

    private async void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        CheckUpdateButton.IsEnabled = false;
        string original = CheckUpdateButton.Content as string ?? "检查更新";
        CheckUpdateButton.Content = "正在检查…";
        try
        {
            await UpdateService.CheckAndApplyAsync(silent: false, owner: this);
        }
        finally
        {
            CheckUpdateButton.Content = original;
            CheckUpdateButton.IsEnabled = true;
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
