using System.Globalization;
using SigXorClipboard.Models;

namespace SigXorClipboard.Tests;

public sealed class ClipboardEntryViewTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1.0 MB")]
    public void FormatBytesUsesInvariantCulture(long bytes, string expected)
    {
        string oldCulture = CultureInfo.CurrentCulture.Name;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(expected, ClipboardEntryView.FormatBytes(bytes));
        }
        finally
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(oldCulture);
        }
    }

    [Fact]
    public void ImageEntryExposesDimensionSizeAndFileName()
    {
        var entry = new ClipboardEntryView
        {
            Id = 1,
            Timestamp = "2026-12-28 10:00:00",
            Type = "image",
            ImagePath = "clipboard_images/shot.png",
            ImageFullPath = @"C:\data\clipboard_images\shot.png",
            ImageBytes = 2048,
            ImageWidth = 1920,
            ImageHeight = 1080,
            IsImage = true,
        };

        Assert.Equal("1920 × 1080", entry.ImageDimensionText);
        Assert.Equal("2.0 KB", entry.ImageSizeText);
        Assert.Equal("shot.png", entry.ImageFileName);
        Assert.Equal("图片", entry.TypeText);
        Assert.Contains("[图片]", entry.PreviewText);
    }
}
