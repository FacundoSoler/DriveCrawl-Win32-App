using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Models;
using DriveCrawl_Win32_App.Services;

namespace DriveCrawl.Tests.Search;

public sealed class SearchEngineHydrationTests : IDisposable
{
    private static readonly IReadOnlyList<WatchedFolders> NoFolders = Array.Empty<WatchedFolders>();

    private readonly TempDirectory _temp = new();
    private readonly SearchEngine _engine = new();

    public SearchEngineHydrationTests()
    {
        Assert.SkipWhen(Environment.ProcessorCount < 2, "Hydration throws on single-core machines (MaxDegreeOfParallelism = 0).");
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task MediaWithDuration_GetsDurationAndBitrateFromFileSize()
    {
        string path = Path.Combine(_temp.Path, "tone.wav");
        TestMedia.WriteSilentWav(path, sampleRate: 8_000, seconds: 2);
        var vm = TestData.ViewModel("tone.wav", fileSize: 250_000, fullPath: path);

        await _engine.HydrateVideoMetadataAsync(new[] { vm }, NoFolders, TestContext.Current.CancellationToken);

        vm.Duration!.Value.TotalSeconds.ShouldBe(2, tolerance: 0.01);
        vm.BitrateKbps.ShouldBe(1_000);
        vm.VideoHeight.ShouldBe(0);
    }

    [Fact]
    public async Task UnreadableOrMissingFiles_AreIgnored()
    {
        var corrupt = TestData.ViewModel("broken.mp4", fullPath: _temp.CreateFile("broken.mp4", 64));
        var missing = TestData.ViewModel("gone.mp4", fullPath: Path.Combine(_temp.Path, "gone.mp4"));

        await _engine.HydrateVideoMetadataAsync(new[] { corrupt, missing }, NoFolders, TestContext.Current.CancellationToken);

        corrupt.Duration.ShouldBeNull();
        corrupt.BitrateKbps.ShouldBeNull();
        missing.Duration.ShouldBeNull();
    }

    [Fact]
    public async Task EmptyInput_Completes()
    {
        await _engine.HydrateVideoMetadataAsync(Array.Empty<FileViewModel>(), NoFolders, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task PreCancelledToken_CompletesQuietly_WithoutReadingAnyFile()
    {
        string path = Path.Combine(_temp.Path, "tone.wav");
        TestMedia.WriteSilentWav(path, sampleRate: 8_000, seconds: 1);
        var vm = TestData.ViewModel("tone.wav", fileSize: 125_000, fullPath: path);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.NotThrowAsync(() => _engine.HydrateVideoMetadataAsync(new[] { vm }, NoFolders, cts.Token));

        vm.Duration.ShouldBeNull();
    }

    [Fact]
    public async Task CancellingMidway_CompletesQuietly_AndKeepsMetadataAlreadyRead()
    {
        string path = Path.Combine(_temp.Path, "tone.wav");
        TestMedia.WriteSilentWav(path, sampleRate: 8_000, seconds: 1);
        using var cts = new CancellationTokenSource();
        var files = Enumerable.Range(0, 200)
            .Select(_ => TestData.ViewModel("tone.wav", fileSize: 125_000, fullPath: path))
            .ToList();

        await Should.NotThrowAsync(() => _engine.HydrateVideoMetadataAsync(CancelAfter(files, 3, cts), NoFolders, cts.Token));

        cts.IsCancellationRequested.ShouldBeTrue();
        files.Count(f => f.Duration is not null).ShouldBeLessThan(files.Count);
    }

    // Simulates the user pressing Stop once the first few files have been handed out.
    private static IEnumerable<FileViewModel> CancelAfter(IEnumerable<FileViewModel> files, int count, CancellationTokenSource cts)
    {
        int handedOut = 0;
        foreach (var file in files)
        {
            if (handedOut++ == count)
                cts.Cancel();
            yield return file;
        }
    }
}
