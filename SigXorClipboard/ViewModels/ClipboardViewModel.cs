using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using SigXorClipboard.Models;
using SigXorClipboard.Services;

namespace SigXorClipboard.ViewModels;

/// <summary>熔岩剪贴板界面状态：历史列表 + 详情 + 还原 / 删除 / 清空 / 导出。</summary>
public sealed class ClipboardViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly (string Mode, string Label)[] ClearModes =
    [
        ("today", "今天"),
        ("yesterday", "昨天"),
        ("daybefore", "前天"),
        ("all", "全部"),
    ];

    private readonly ClipboardService _service;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _messageTimer;

    public ClipboardViewModel(ClipboardService service)
    {
        _service = service;
        Entries = [];

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _timer.Tick += (_, _) => Reload();
        _timer.Start();

        // 状态栏的操作反馈显示几秒后自动消失，统计信息常驻。
        _messageTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _messageTimer.Tick += (_, _) =>
        {
            _messageTimer.Stop();
            Message = string.Empty;
        };

        Reload();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<ClipboardEntryView> Entries { get; }

    private string _search = string.Empty;
    public string Search
    {
        get => _search;
        set
        {
            if (SetField(ref _search, value))
                Reload();
        }
    }

    private string _typeFilter = string.Empty;
    public string TypeFilter
    {
        get => _typeFilter;
        set
        {
            if (SetField(ref _typeFilter, value))
                Reload();
        }
    }

    private ClipboardEntryView? _selected;
    public ClipboardEntryView? Selected
    {
        get => _selected;
        set => SetField(ref _selected, value);
    }

    private string _message = string.Empty;
    public string Message
    {
        get => _message;
        private set
        {
            if (!SetField(ref _message, value))
                return;
            _messageTimer.Stop();
            if (!string.IsNullOrEmpty(value))
                _messageTimer.Start();
        }
    }

    private string _statsText = string.Empty;
    public string StatsText
    {
        get => _statsText;
        private set => SetField(ref _statsText, value);
    }

    public void Reload()
    {
        try
        {
            long? selectedId = Selected?.Id;
            var fresh = _service.GetEntries(Search, TypeFilter);
            Entries.Clear();
            foreach (var entry in fresh)
                Entries.Add(entry);
            Selected = selectedId is null ? null : Entries.FirstOrDefault(e => e.Id == selectedId);
            RefreshStats();
        }
        catch (Exception ex)
        {
            Message = $"读取剪贴板历史失败：{ex.Message}";
        }
    }

    private void RefreshStats()
    {
        ClipboardStatsView stats = _service.GetStats();
        StatsText = $"保留最近 {stats.RetentionDays} 天 · 共 {stats.Total} 条 · 文本 {stats.Text} · 图片 {stats.Image}";
    }

    public void Paste(ClipboardEntryView? entry)
    {
        var target = entry ?? Selected;
        if (target is null)
            return;
        string? error = _service.Paste(target.Id);
        if (error is null)
        {
            // 复制即把该条移动到最前（时间戳更新为现在），刷新列表顺序。
            Reload();
            Message = "已写入系统剪贴板";
        }
        else
        {
            Message = error;
        }
    }

    public void Delete(ClipboardEntryView? entry)
    {
        var target = entry ?? Selected;
        if (target is null)
            return;
        string? error = _service.Delete(target.Id);
        Message = error is null ? "已删除 1 条" : error;
        Selected = null;
        Reload();
    }

    /// <summary>按时间范围清空当前类型筛选对应的历史。</summary>
    public void Clear(string mode)
    {
        string label = ClearModes.FirstOrDefault(m => m.Mode == mode).Label ?? mode;
        string? type = string.IsNullOrEmpty(TypeFilter) ? null : TypeFilter;
        string typeLabel = type switch
        {
            "text" => "文本",
            "image" => "图片",
            _ => "全部",
        };

        string prompt = $"清空「{label}」的{typeLabel}记录？";
        var owner = Application.Current?.MainWindow;
        MessageBoxResult choice = owner is not null
            ? MessageBox.Show(owner, prompt, "清空剪贴板历史", MessageBoxButton.YesNo, MessageBoxImage.Warning)
            : MessageBox.Show(prompt, "清空剪贴板历史", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (choice != MessageBoxResult.Yes)
            return;

        int removed = _service.Clear(mode, type);
        Message = removed > 0 ? $"已删除 {removed} 条" : "没有符合条件的记录";
        Selected = null;
        Reload();
    }

    /// <summary>把当前选中的一条记录另存为文件：图片存 PNG，文本存 TXT。</summary>
    public void SaveAs(ClipboardEntryView? entry)
    {
        var target = entry ?? Selected;
        if (target is null)
        {
            Message = "请先选择一条记录";
            return;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "另存为",
            FileName = EntrySaver.DefaultFileName(target),
            Filter = target.IsImage ? "PNG 图片|*.png|所有文件|*.*" : "文本文件|*.txt|所有文件|*.*",
            DefaultExt = target.IsImage ? ".png" : ".txt",
        };
        if (dialog.ShowDialog() != true)
            return;

        string? error = EntrySaver.Save(target, dialog.FileName);
        Message = error is null ? $"已另存为 {dialog.FileName}" : $"另存为失败：{error}";
    }

    public void Export()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = _service.DefaultExportFileName,
            Filter = "文本文件|*.txt|所有文件|*.*",
        };
        if (dialog.ShowDialog() != true)
            return;

        string? error = _service.ExportTo(dialog.FileName);
        Message = error is null ? $"已导出到 {dialog.FileName}" : $"导出失败：{error}";
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    public void Dispose()
    {
        _timer.Stop();
        _messageTimer.Stop();
    }
}
