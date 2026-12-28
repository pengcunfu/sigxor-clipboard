using System.IO;
using System.Text;
using SigXorClipboard.Models;
using SigXorClipboard.Services;

namespace SigXorClipboard.Tests;

public sealed class EntrySaverTests : IDisposable
{
    private readonly string _dir;

    public EntrySaverTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "SigXorClipboardTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    private static ClipboardEntryView Text(string? text, string timestamp = "2026-12-28 16:12:16") => new()
    {
        Id = 1,
        Timestamp = timestamp,
        Type = "text",
        Text = text,
    };

    private static ClipboardEntryView Image(string? fullPath, string? stored = "shot.png") => new()
    {
        Id = 2,
        Timestamp = "2026-12-28 16:12:16",
        Type = "image",
        ImagePath = stored,
        ImageFullPath = fullPath,
        IsImage = true,
    };

    [Fact]
    public void SaveTextWritesOriginalContentAsUtf8WithoutBom()
    {
        string target = Path.Combine(_dir, "out.txt");
        string content = "第一行\n第二行\tTab ✓";
        var entry = Text(content);

        string? error = EntrySaver.Save(entry, target);

        Assert.Null(error);
        byte[] bytes = File.ReadAllBytes(target);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        Assert.Equal(content, Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public void SaveImageCopiesSourceBytes()
    {
        string source = Path.Combine(_dir, "src.png");
        byte[] payload = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3, 4];
        File.WriteAllBytes(source, payload);
        string target = Path.Combine(_dir, "saved.png");

        string? error = EntrySaver.Save(Image(source), target);

        Assert.Null(error);
        Assert.Equal(payload, File.ReadAllBytes(target));
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void SaveImageToSamePathIsNoOp()
    {
        string source = Path.Combine(_dir, "same.png");
        byte[] payload = [1, 2, 3];
        File.WriteAllBytes(source, payload);

        string? error = EntrySaver.Save(Image(source), source);

        Assert.Null(error);
        Assert.Equal(payload, File.ReadAllBytes(source));
    }

    [Fact]
    public void SaveImageReportsMissingSource()
    {
        string target = Path.Combine(_dir, "saved.png");

        string? error = EntrySaver.Save(Image(Path.Combine(_dir, "missing.png")), target);

        Assert.NotNull(error);
        Assert.False(File.Exists(target));
    }

    [Fact]
    public void SaveReportsWriteFailure()
    {
        string target = Path.Combine(_dir, "no-such-dir", "out.txt");

        string? error = EntrySaver.Save(Text("abc"), target);

        Assert.NotNull(error);
    }

    [Fact]
    public void DefaultFileNameForImageKeepsOriginalName()
    {
        Assert.Equal("20261228_161216_432.png", EntrySaver.DefaultFileName(Image(@"C:\data\clipboard_images\20261228_161216_432.png", "20261228_161216_432.png")));
        Assert.StartsWith("image_", EntrySaver.DefaultFileName(Image(null, null)));
        Assert.EndsWith(".png", EntrySaver.DefaultFileName(Image(null, null)));
    }

    [Fact]
    public void DefaultFileNameForTextUsesEntryTimestamp()
    {
        Assert.Equal(
            "clipboard_text_20261228_161216.txt",
            EntrySaver.DefaultFileName(Text("hi", "2026-12-28 16:12:16")));
        Assert.EndsWith(".txt", EntrySaver.DefaultFileName(Text("hi", "not-a-timestamp")));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }
}
