using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App.Data;
using DriveCrawl_Win32_App.Models;
using DriveCrawl_Win32_App.Services;
using Microsoft.Data.Sqlite;

namespace DriveCrawl.Tests.Search;

public sealed class VideoMetadataCacheTests : IDisposable
{
    private const int FolderA = 1;
    private const int FolderB = 2;

    private readonly TempDirectory _temp = new();
    private readonly string _connectionString;
    private readonly VideoMetadataCache _cache;

    public VideoMetadataCacheTests()
    {
        // Pooling off so the temp file is released and can be deleted when the test ends.
        _connectionString = DatabaseLocation.BuildConnectionString(Path.Combine(_temp.Path, "library.db")) + ";Pooling=False";
        new SchemaMigrator(_connectionString, EmbeddedSchemaMigrations.Load()).MigrateToLatest();
        Execute($"""INSERT INTO WatchedFolders (Id, Path) VALUES ({FolderA}, 'C:\a'), ({FolderB}, 'D:\b');""");
        _cache = new VideoMetadataCache(_connectionString);
    }

    public void Dispose() => _temp.Dispose();

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_BlankConnectionString_Throws(string connectionString)
    {
        Should.Throw<ArgumentException>(() => new VideoMetadataCache(connectionString));
    }

    [Fact]
    public void SaveThenLoad_RoundTripsEveryValue()
    {
        var video = Video(FolderA, @"Movies\film.mp4", fileSize: 5_000, modifiedUtcTicks: 638_000_000_000_000_123,
            duration: TimeSpan.FromTicks(1_234_567_891), width: 1920, height: 1080);

        _cache.Save(new[] { video });
        var loaded = _cache.Load(new[] { FolderA });

        loaded.Values.ShouldHaveSingleItem().ShouldBe(video);
    }

    [Fact]
    public void Load_OnlyReturnsTheRequestedFolders()
    {
        _cache.Save(new[] { Video(FolderA, "a.mp4"), Video(FolderB, "b.mp4") });

        var loaded = _cache.Load(new[] { FolderB });

        loaded.Keys.ShouldBe(new[] { new VideoFileKey(FolderB, "b.mp4") });
    }

    [Fact]
    public void Load_NoFolders_ReturnsEmpty()
    {
        _cache.Save(new[] { Video(FolderA, "a.mp4") });

        _cache.Load(Array.Empty<int>()).ShouldBeEmpty();
    }

    [Fact]
    public void Load_MatchesRelativePathIgnoringCase()
    {
        _cache.Save(new[] { Video(FolderA, @"Movies\Film.mp4") });

        var loaded = _cache.Load(new[] { FolderA });

        loaded.ShouldContainKey(new VideoFileKey(FolderA, @"MOVIES\film.MP4"));
    }

    [Fact]
    public void Load_TwoRowsDifferingOnlyInNonAsciiCase_TheNewestWins()
    {
        // NOCASE folds only ASCII, so the database accepts both spellings while the dictionary sees one key.
        _cache.Save(new[] { Video(FolderA, "Été.mp4", width: 640) });
        _cache.Save(new[] { Video(FolderA, "été.mp4", width: 1280) });

        var loaded = _cache.Load(new[] { FolderA });

        Scalar("SELECT COUNT(*) FROM Files;").ShouldBe(2);
        loaded.Values.ShouldHaveSingleItem().Properties.Width.ShouldBe(1280);
    }

    [Fact]
    public void Load_DatabaseUnavailable_ReturnsEmpty()
    {
        UnavailableCache().Load(new[] { FolderA }).ShouldBeEmpty();
    }

    [Fact]
    public void Save_DatabaseUnavailable_DoesNotThrow()
    {
        Should.NotThrow(() => UnavailableCache().Save(new[] { Video(FolderA, "a.mp4") }));
    }

    [Fact]
    public void Save_SameRelativePathUnderTwoFolders_KeepsBothApart()
    {
        _cache.Save(new[] { Video(FolderA, "same.mp4", width: 640), Video(FolderB, "same.mp4", width: 1280) });

        var loaded = _cache.Load(new[] { FolderA, FolderB });

        loaded[new VideoFileKey(FolderA, "same.mp4")].Properties.Width.ShouldBe(640);
        loaded[new VideoFileKey(FolderB, "same.mp4")].Properties.Width.ShouldBe(1280);
    }

    [Fact]
    public void Save_ExistingFile_UpdatesItsRowInsteadOfAddingOne()
    {
        _cache.Save(new[] { Video(FolderA, "film.mp4", fileSize: 100, width: 640) });
        var edited = Video(FolderA, "FILM.mp4", fileSize: 200, modifiedUtcTicks: 99, width: 1920);

        _cache.Save(new[] { edited });

        _cache.Load(new[] { FolderA }).Values.ShouldHaveSingleItem().ShouldBe(edited);
        Scalar("SELECT COUNT(*) FROM Files;").ShouldBe(1);
        Scalar("SELECT COUNT(*) FROM VideoMetadata;").ShouldBe(1);
    }

    [Fact]
    public void Save_FailingRow_RollsBackTheWholeBatchWithoutThrowing()
    {
        var valid = Video(FolderA, "ok.mp4");
        var unknownFolder = Video(999, "orphan.mp4");

        Should.NotThrow(() => _cache.Save(new[] { valid, unknownFolder }));

        Scalar("SELECT COUNT(*) FROM Files;").ShouldBe(0);
    }

    [Fact]
    public void Save_Nothing_DoesNotCreateTheDatabase()
    {
        string databasePath = Path.Combine(_temp.Path, "none.db");
        var cache = new VideoMetadataCache(DatabaseLocation.BuildConnectionString(databasePath) + ";Pooling=False");

        cache.Save(Array.Empty<CachedVideo>());

        File.Exists(databasePath).ShouldBeFalse();
    }

    [Theory]
    [InlineData(100, 42, true)]
    [InlineData(101, 42, false)]
    [InlineData(100, 43, false)]
    public void IsCurrentFor_RequiresExactSizeAndModifiedTime(long fileSize, long modifiedUtcTicks, bool expected)
    {
        var video = Video(FolderA, "a.mp4", fileSize: 100, modifiedUtcTicks: 42);

        video.IsCurrentFor(fileSize, modifiedUtcTicks).ShouldBe(expected);
    }

    [Theory]
    [InlineData(@"C:\a\film.mp4", FolderA, "film.mp4")]
    [InlineData(@"c:\A\Sub\film.mp4", FolderA, @"Sub\film.mp4")]
    [InlineData(@"D:\b\film.mp4", FolderB, "film.mp4")]
    public void ForPath_FileInsideAFolder_ReturnsThatFolderAndTheRelativePath(string fullPath, int folderId, string relativePath)
    {
        var key = VideoFileKey.ForPath(fullPath, Folders());

        key.ShouldBe(new VideoFileKey(folderId, relativePath));
    }

    [Theory]
    [InlineData(@"C:\ab\film.mp4")]
    [InlineData(@"C:\film.mp4")]
    [InlineData(@"E:\a\film.mp4")]
    public void ForPath_FileOutsideEveryFolder_ReturnsNull(string fullPath)
    {
        VideoFileKey.ForPath(fullPath, Folders()).ShouldBeNull();
    }

    [Fact]
    public void ForPath_DriveRootFolder_ReturnsPathBelowTheRoot()
    {
        var root = new WatchedFolders { Id = 7, Path = @"F:\" };

        VideoFileKey.ForPath(@"F:\Movies\film.mp4", new[] { root }).ShouldBe(new VideoFileKey(7, @"Movies\film.mp4"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ForPath_FolderWithBlankPath_IsSkipped(string blankPath)
    {
        var folders = new[] { new WatchedFolders { Id = 9, Path = blankPath } }.Concat(Folders());

        VideoFileKey.ForPath(@"C:\a\film.mp4", folders).ShouldBe(new VideoFileKey(FolderA, "film.mp4"));
    }

    private VideoMetadataCache UnavailableCache() =>
        new(DatabaseLocation.BuildConnectionString(Path.Combine(_temp.Path, "no-such-dir", "library.db")));

    private static WatchedFolders[] Folders() => new[]
    {
        new WatchedFolders { Id = FolderA, Path = @"C:\a" },
        new WatchedFolders { Id = FolderB, Path = @"D:\b" },
    };

    private static CachedVideo Video(int folderId, string relativePath, long fileSize = 100, long modifiedUtcTicks = 42,
        TimeSpan? duration = null, int width = 1920, int height = 1080) =>
        new(new VideoFileKey(folderId, relativePath), fileSize, modifiedUtcTicks,
            new VideoProperties(duration ?? TimeSpan.FromSeconds(10), width, height));

    private void Execute(string sql)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private long Scalar(string sql)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }
}
