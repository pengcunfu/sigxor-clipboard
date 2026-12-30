using System.ComponentModel;
using System.Windows;

namespace SigxorClipboard.Views;

/// <summary>更新下载进度对话框：下载期间不允许用户关闭，完成后由调用方关闭。</summary>
public partial class UpdateProgressDialog : Window
{
    private bool _canClose;

    public UpdateProgressDialog(string version)
    {
        InitializeComponent();
        TitleText.Text = $"正在下载 v{version}…";
    }

    public void Report(int percent)
    {
        int value = Math.Clamp(percent, 0, 100);
        Progress.Value = value;
        PercentText.Text = $"{value}%";
    }

    /// <summary>标记下载完成，允许对话框关闭。</summary>
    public void Complete()
    {
        _canClose = true;
        Progress.Value = 100;
        PercentText.Text = "100%";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_canClose)
            e.Cancel = true;
        base.OnClosing(e);
    }
}
