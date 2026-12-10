using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Models;

namespace DriveCrawl.Tests.Search;

public class ThumbnailsOptionTests
{
    [Theory]
    [InlineData(FileTypeFilter.Videos)]
    [InlineData(FileTypeFilter.Photos)]
    public void SupportsThumbnails_MediaFileType_ReturnsTrue(FileTypeFilter fileTypeFilter)
    {
        MainWindow.SupportsThumbnails(fileTypeFilter).ShouldBeTrue();
    }

    [Theory]
    [InlineData(FileTypeFilter.AllFiles)]
    [InlineData(FileTypeFilter.Other)]
    public void SupportsThumbnails_NonMediaFileType_ReturnsFalse(FileTypeFilter fileTypeFilter)
    {
        MainWindow.SupportsThumbnails(fileTypeFilter).ShouldBeFalse();
    }
}
