using DriveCrawl.Tests.DataLocations;
using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App;
using DriveCrawl_Win32_App.Data;
using DriveCrawl_Win32_App.Services;
using DriveCrawl_Win32_App.Views;
using NSubstitute;

namespace DriveCrawl.Tests.Search;

public sealed class ClearFiltersTests : IDisposable
{
    private readonly DataLocationTestContext _context = new();

    public void Dispose() => _context.Dispose();

    [WpfFact]
    public void ClearFilters_AllFiltersSet_EmptiesThemAndResetsResolutionToAll()
    {
        var window = CreateWindow();
        window.TxtFilter.Text = "holiday";
        window.TxtBitRate.Text = "5000";
        window.CmbResolution.SelectedIndex = 2;

        window.ClearFilters();

        window.TxtFilter.Text.ShouldBeEmpty();
        window.TxtBitRate.Text.ShouldBeEmpty();
        window.CmbResolution.Text.ShouldBe("ALL");
        window.Close();
    }

    [WpfFact]
    public void ClearFilters_OperatorsChanged_LeavesOperatorsAsTheyWere()
    {
        var window = CreateWindow();
        window.CmbBitrateOp.SelectedIndex = 2;
        window.CmbVideoHeightOp.SelectedIndex = 1;

        window.ClearFilters();

        window.CmbBitrateOp.SelectedIndex.ShouldBe(2);
        window.CmbVideoHeightOp.SelectedIndex.ShouldBe(1);
        window.Close();
    }

    private MainWindow CreateWindow()
    {
        WpfTestApplication.EnsureCreated();
        var dataLocations = _context.CreateService();
        var dialogs = Substitute.For<IUserDialogs>();
        var searchLocationsPrompt = new SearchLocationsPrompt(
            Substitute.For<ISearchLocationStore>(), dialogs, Substitute.For<IFolderPicker>(), Substitute.For<IPathProbe>(),
            dataLocations, new DataLocationPrompt(dataLocations, dialogs));
        string databasePath = Path.Combine(_context.AppBaseDirectory, "MediaLibrary.db");

        // The window is never shown, so Loaded never fires and the database is never opened.
        return new MainWindow(new DatabaseService($"Data Source={databasePath};Pooling=False"), new SearchEngine(), searchLocationsPrompt);
    }
}
