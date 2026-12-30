using System.IO;
using SigxorClipboard.Infrastructure;

namespace SigxorClipboard.Tests;

public sealed class AppPathsTests
{
    [Fact]
    public void DataDirectoryUsesNewProductIdentifier()
    {
        Assert.Equal("SigxorClipboard", AppPaths.ProductName);
        Assert.EndsWith(Path.Combine("FNSoftware", "SigxorClipboard"), AppPaths.DataDirectory);
    }

    [Fact]
    public void LegacyDirectoriesIncludeRenamedProductDirectory()
    {
        string oldDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "FNSoftware",
            "SigXorClipboard");

        Assert.Equal(oldDir, AppPaths.LegacyProductDataDirectory);
        Assert.Contains(AppPaths.LegacyProductDataDirectory, AppPaths.LegacyDataDirectories);
        Assert.Equal(Path.Combine(oldDir, "settings.json"), AppPaths.LegacyProductSettingsPath);
    }
}
