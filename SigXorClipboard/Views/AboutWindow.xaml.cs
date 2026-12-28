using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace SigXorClipboard.Views;

/// <summary>关于对话框：应用名称、版本、简介与项目信息。</summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"SigXorClipboard {VersionInfo.Version}";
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

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
