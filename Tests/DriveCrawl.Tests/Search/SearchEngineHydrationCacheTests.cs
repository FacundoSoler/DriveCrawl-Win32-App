using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Data;
using DriveCrawl_Win32_App.Models;
using DriveCrawl_Win32_App.Services;
using Microsoft.Data.Sqlite;

namespace DriveCrawl.Tests.Search;

public sealed class SearchEngineHydrationCacheTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly VideoMetadataCache _cache;
    private readonly SearchEngine _engine;
    private readonly WatchedFolders[] _folders;

    public SearchEngineHydrationCacheTests()
    {
        Assert.SkipWhen(Environment.ProcessorCount < 2, "Hydration throws on single-core machines (MaxDegreeOfParallelism = 0).");

        // Pooling off so the temp file is released and can be deleted when the test ends.
        string connectionString = DatabaseLocation.BuildConnectionString(Path.Combine(_temp.Path, "library.db")) + ";Pooling=False";
        new SchemaMigrator(connectionString, EmbeddedSchemaMigrations.Load()).MigrateToLatest();

        string mediaFolder = _temp.CreateSubdirectory("media");
        InsertWatchedFolder(connectionString, mediaFolder);

        _folders = new[] { new WatchedFolders { Id = 1, Path = mediaFolder } };
        _cache = new VideoMetadataCache(connectionString);
        _engine = new SearchEngine(_cache);
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task HydrateVideoMetadataAsync_CacheHit_UsesCachedValuesWithoutReadingTheFile()
    {
        var vm = FoundFile(_temp.CreateFile(@"media\fake.mp4", 64), fileSize: 250_000);
        SeedCache("fake.mp4", vm, TimeSpan.FromSeconds(2), width: 1280, height: 720);

        await Hydrate(vm);

        vm.Duration.ShouldBe(TimeSpan.FromSeconds(2));
        vm.BitrateKbps.ShouldBe(1_000);
        vm.VideoWidth.ShouldBe(1280);
        vm.VideoHeight.ShouldBe(720);
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_CacheHitWithZeroDuration_LeavesMetadataEmpty()
    {
        var vm = FoundFile(_temp.CreateFile(@"media\silent.mp4", 64));
        SeedCache("silent.mp4", vm, TimeSpan.Zero, width: 1280, height: 720);

        await Hydrate(vm);

        vm.Duration.ShouldBeNull();
        vm.VideoHeight.ShouldBe(0);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public async Task HydrateVideoMetadataAsync_SizeOrModifiedTimeChanged_ReadsTheFileAgain(long sizeDelta, long ticksDelta)
    {
        var vm = FoundFile(WriteWav(@"media\tone.wav", seconds: 2), fileSize: 250_000);
        long modifiedUtcTicks = vm.ModifiedAt.ToUniversalTime().Ticks;
        _cache.Save(new[]
        {
            new CachedVideo(new VideoFileKey(1, "tone.wav"), vm.FileSize + sizeDelta, modifiedUtcTicks + ticksDelta,
                new VideoProperties(TimeSpan.FromSeconds(99), 1280, 720))
        });

        await Hydrate(vm);

        vm.Duration.ShouldNotBeNull().TotalSeconds.ShouldBe(2, tolerance: 0.01);
        vm.BitrateKbps.ShouldBe(1_000);
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_Miss_SavesWhatTagLibRead()
    {
        var vm = FoundFile(WriteWav(@"media\Sub\tone.wav", seconds: 2));

        await Hydrate(vm);

        var saved = _cache.Load(new[] { 1 }).Values.ShouldHaveSingleItem();
        saved.Key.ShouldBe(new VideoFileKey(1, @"Sub\tone.wav"));
        saved.FileSize.ShouldBe(vm.FileSize);
        saved.ModifiedUtcTicks.ShouldBe(vm.ModifiedAt.ToUniversalTime().Ticks);
        saved.Properties.Duration.ShouldBe(vm.Duration.ShouldNotBeNull());
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_Miss_UpdatesTheStaleRow()
    {
        var vm = FoundFile(WriteWav(@"media\tone.wav", seconds: 2));
        _cache.Save(new[]
        {
            new CachedVideo(new VideoFileKey(1, "tone.wav"), 1, 1, new VideoProperties(TimeSpan.FromSeconds(99), 1, 1))
        });

        await Hydrate(vm);

        var saved = _cache.Load(new[] { 1 }).Values.ShouldHaveSingleItem();
        saved.IsCurrentFor(vm.FileSize, vm.ModifiedAt.ToUniversalTime().Ticks).ShouldBeTrue();
        saved.Properties.Duration.TotalSeconds.ShouldBe(2, tolerance: 0.01);
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_UnreadableFile_IsNotCached()
    {
        var vm = FoundFile(_temp.CreateFile(@"media\broken.mp4", 64));

        await Hydrate(vm);

        vm.Duration.ShouldBeNull();
        _cache.Load(new[] { 1 }).ShouldBeEmpty();
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_FileOutsideEveryFolder_IsReadButNotCached()
    {
        var vm = FoundFile(WriteWav(@"elsewhere\tone.wav", seconds: 2));

        await Hydrate(vm);

        vm.Duration.ShouldNotBeNull();
        _cache.Load(new[] { 1 }).ShouldBeEmpty();
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_DatabaseUnavailable_StillReadsEveryFile()
    {
        string brokenConnection = DatabaseLocation.BuildConnectionString(Path.Combine(_temp.Path, "no-such-dir", "library.db"));
        var engine = new SearchEngine(new VideoMetadataCache(brokenConnection));
        var vm = FoundFile(WriteWav(@"media\tone.wav", seconds: 2), fileSize: 250_000);

        await Should.NotThrowAsync(() => engine.HydrateVideoMetadataAsync(new[] { vm }, _folders, TestContext.Current.CancellationToken));

        vm.Duration.ShouldNotBeNull().TotalSeconds.ShouldBe(2, tolerance: 0.01);
        vm.BitrateKbps.ShouldBe(1_000);
    }

    [Fact]
    public async Task HydrateVideoMetadataAsync_FolderWithBlankPath_StillHydratesAndCaches()
    {
        var folders = new[] { new WatchedFolders { Id = 2, Path = "" } }.Concat(_folders).ToList();
        var vm = FoundFile(WriteWav(@"media\tone.wav", seconds: 2));

        await _engine.HydrateVideoMetadataAsync(new[] { vm }, folders, TestContext.Current.CancellationToken);

        vm.Duration.ShouldNotBeNull();
        _cache.Load(new[] { 1 }).Keys.ShouldBe(new[] { new VideoFileKey(1, "tone.wav") });
    }

    private static void InsertWatchedFolder(string connectionString, string path)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO WatchedFolders (Id, Path) VALUES (1, $path);";
        command.Parameters.AddWithValue("$path", path);
        command.ExecuteNonQuery();
    }

    private Task Hydrate(FileViewModel vm) =>
        _engine.HydrateVideoMetadataAsync(new[] { vm }, _folders, TestContext.Current.CancellationToken);

    private string WriteWav(string relativePath, int seconds)
    {
        string path = Path.Combine(_temp.Path, relativePath);
        Directory.CreateDirectory(new FileInfo(path).DirectoryName ?? _temp.Path);
        TestMedia.WriteSilentWav(path, sampleRate: 8_000, seconds: seconds);
        return path;
    }

    // Mirrors what SearchEngine.Search records for a file found by the walk.
    private static FileViewModel FoundFile(string path, long? fileSize = null)
    {
        var info = new FileInfo(path);
        var vm = TestData.ViewModel(info.Name, fileSize: fileSize ?? info.Length, fullPath: path);
        vm.ModifiedAt = info.LastWriteTime;
        return vm;
    }

    private void SeedCache(string relativePath, FileViewModel vm, TimeSpan duration, int width, int height)
    {
        _cache.Save(new[]
        {
            new CachedVideo(new VideoFileKey(1, relativePath), vm.FileSize, vm.ModifiedAt.ToUniversalTime().Ticks,
                new VideoProperties(duration, width, height))
        });
    }
}
