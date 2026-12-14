using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App.Services;
using Shouldly;

namespace DriveCrawl.Tests.Services;

public class FileSystemOperationsTests
{
    private const int MaxPathLength = 260;

    [Fact]
    public void GetVlcCompatiblePath_PathShorterThanMaxPath_ReturnsPathUnchanged()
    {
        using var directory = new TempDirectory();
        string filePath = directory.CreateFile("short video.mp4");

        string result = FileSystemOperations.GetVlcCompatiblePath(filePath);

        result.ShouldBe(filePath);
    }

    // Relies on the temp volume generating 8.3 names, as NTFS system drives do by default.
    [Fact]
    public void GetVlcCompatiblePath_ExistingPathLongerThanMaxPath_ReturnsShortPathToSameFile()
    {
        using var directory = new TempDirectory();
        string filePath = directory.CreateFile(Path.Combine(new string('d', 120), new string('f', 150) + ".mp4"));

        string result = FileSystemOperations.GetVlcCompatiblePath(filePath);

        filePath.Length.ShouldBeGreaterThanOrEqualTo(MaxPathLength);
        result.Length.ShouldBeLessThan(MaxPathLength);
        File.Exists(result).ShouldBeTrue();
    }

    [Fact]
    public void GetVlcCompatiblePath_MissingPathLongerThanMaxPath_ReturnsPathUnchanged()
    {
        using var directory = new TempDirectory();
        string filePath = Path.Combine(directory.Path, new string('d', 120), new string('f', 150) + ".mp4");

        string result = FileSystemOperations.GetVlcCompatiblePath(filePath);

        result.ShouldBe(filePath);
    }
}
