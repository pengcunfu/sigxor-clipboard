using System.IO;
using SigXorClipboard.Models;
using SigXorClipboard.Services;

namespace SigXorClipboard.Tests;

public sealed class HistoryStoreTests : IDisposable
{
    private readonly string _dir;
    private readonly string _dbPath;

    public HistoryStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "SigXorClipboardTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _dbPath = Path.Combine(_dir, "clipboard.db");
    }

    private static ClipboardEntry Text(string timestamp, string text) => new()
    {
        Timestamp = timestamp,
        Type = "text",
        Text = text,
    };

    private static ClipboardEntry Image(string timestamp, string name) => new()
    {
        Timestamp = timestamp,
        Type = "image",
        ImagePath = name,
    };

    [Fact]
    public void InsertDeduplicatesAndMovesExistingEntryToNewTimestamp()
    {
        using var store = new HistoryStore(_dbPath);
        store.Open();

        var first = store.Insert(Text("2026-12-27 10:00:00", "hello"));
        var second = store.Insert(Text("2026-12-28 10:00:00", "hello"));

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1, store.Count());
        var items = store.Query(new HistoryQuery());
        Assert.Single(items);
        Assert.Equal("2026-12-28 10:00:00", items[0].Timestamp);
    }

    [Fact]
    public void QueryFiltersByTypeAndSearchText()
    {
        using var store = new HistoryStore(_dbPath);
        store.Open();

        store.Insert(Text("2026-12-28 09:00:00", "alpha content"));
        store.Insert(Text("2026-12-28 09:01:00", "beta content"));
        store.Insert(Image("2026-12-28 09:02:00", "shot_100%.png"));

        Assert.Equal(2, store.Query(new HistoryQuery(Type: "text")).Count);
        Assert.Single(store.Query(new HistoryQuery(Type: "image")));
        Assert.Single(store.Query(new HistoryQuery(Search: "beta")));
        Assert.Empty(store.Query(new HistoryQuery(Search: "100%", Type: "text")));
        Assert.Single(store.Query(new HistoryQuery(Search: "100%", Type: "image")));
    }

    [Fact]
    public void DeleteRangeDeleteBeforeAndCountWork()
    {
        using var store = new HistoryStore(_dbPath);
        store.Open();

        store.Insert(Text("2026-12-26 10:00:00", "old"));
        store.Insert(Text("2026-12-27 10:00:00", "mid"));
        store.Insert(Text("2026-12-28 10:00:00", "new"));
        Assert.Equal(2, store.Count(new HistoryQuery(SinceTimestamp: "2026-12-27 00:00:00")));

        Assert.Equal(1, store.DeleteRange("2026-12-27 00:00:00", "2026-12-28 00:00:00"));
        Assert.Equal(1, store.DeleteBefore("2026-12-28 00:00:00"));
        var remaining = store.Query(new HistoryQuery());
        Assert.Single(remaining);
        Assert.Equal("new", remaining[0].Text);

        Assert.Equal(1, store.DeleteAll("text"));
        Assert.Equal(0, store.Count());
    }

    [Fact]
    public void UpdateTimestampMovesEntryToTopWithoutDuplicating()
    {
        using var store = new HistoryStore(_dbPath);
        store.Open();

        var older = store.Insert(Text("2026-12-28 09:00:00", "older"));
        store.Insert(Text("2026-12-28 10:00:00", "newest"));

        Assert.True(store.UpdateTimestamp(older.Id, "2026-12-28 11:00:00"));
        Assert.False(store.UpdateTimestamp(999999, "2026-12-28 12:00:00"));

        var items = store.Query(new HistoryQuery());
        Assert.Equal(2, items.Count);
        Assert.Equal("older", items[0].Text);
        Assert.Equal("2026-12-28 11:00:00", items[0].Timestamp);
    }

    [Fact]
    public void CountByTypeReportsPerTypeCounts()
    {
        using var store = new HistoryStore(_dbPath);
        store.Open();
        store.Insert(Text("2026-12-28 09:00:00", "a"));
        store.Insert(Text("2026-12-28 09:01:00", "b"));
        store.Insert(Image("2026-12-28 09:02:00", "a.png"));

        var counts = store.CountByType("2026-12-28 00:00:00");

        Assert.Equal(2, counts["text"]);
        Assert.Equal(1, counts["image"]);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }
}
