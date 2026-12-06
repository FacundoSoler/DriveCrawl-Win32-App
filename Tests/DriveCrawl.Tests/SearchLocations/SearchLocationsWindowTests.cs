using System.Windows;
using System.Windows.Threading;
using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App.Data;
using DriveCrawl_Win32_App.Models;
using DriveCrawl_Win32_App.Services;
using DriveCrawl_Win32_App.ViewModels;
using DriveCrawl_Win32_App.Views;
using NSubstitute;

namespace DriveCrawl.Tests.SearchLocations;

public class SearchLocationsWindowTests
{
    [WpfFact]
    public void Window_LoadsItsXaml_AndBindsToTheViewModel()
    {
        WpfTestApplication.EnsureCreated();
        var store = Substitute.For<ISearchLocationStore>();
        store.GetAll().Returns(new[] { new WatchedFolders { Id = 1, Path = @"D:\Media", Priority = 2 } });
        var vm = new SearchLocationsViewModel(store, Substitute.For<IUserDialogs>(), Substitute.For<IFolderPicker>(), Substitute.For<IPathProbe>());
        vm.Load();

        var window = new SearchLocationsWindow(vm);

        window.DataContext.ShouldBeSameAs(vm);
        window.Close();
    }

    [WpfFact]
    public void Window_WithLibrary_ShowsTheLibraryPanelWithItsLocationAndPath()
    {
        var window = CreateWindow(@"C:\Users\Someone\AppData\Local\DriveCrawl\MediaLibrary.db", "In your Windows user profile");

        window.LibraryPanel.Visibility.ShouldBe(Visibility.Visible);
        window.LibraryLocationNameRun.Text.ShouldBe("In your Windows user profile");
        window.LibraryPathText.Text.ShouldBe(@"C:\Users\Someone\AppData\Local\DriveCrawl\MediaLibrary.db");
        window.Close();
    }

    [WpfFact]
    public void Window_WithoutLibraryPath_HidesTheLibraryPanel()
    {
        var window = CreateWindow(string.Empty, string.Empty);

        window.LibraryPanel.Visibility.ShouldBe(Visibility.Collapsed);
        window.Close();
    }

    [WpfFact]
    public void ChangeLocationButton_Click_RaisesChangeLibraryLocationRequested()
    {
        var window = CreateWindow(@"C:\Data\MediaLibrary.db", "Next to DriveCrawl (portable)");
        bool raised = false;
        window.ChangeLibraryLocationRequested += (_, _) => raised = true;

        window.ChangeLibraryLocationButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        raised.ShouldBeTrue();
        window.Close();
    }

    [WpfFact]
    public void Constructor_NullViewModel_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new SearchLocationsWindow(null!));
    }

    private static SearchLocationsWindow CreateWindow(string libraryPath, string libraryLocationName)
    {
        WpfTestApplication.EnsureCreated();
        var store = Substitute.For<ISearchLocationStore>();
        store.GetAll().Returns(Array.Empty<WatchedFolders>());
        var vm = new SearchLocationsViewModel(store, Substitute.For<IUserDialogs>(), Substitute.For<IFolderPicker>(), Substitute.For<IPathProbe>())
        {
            LibraryPath = libraryPath,
            LibraryLocationName = libraryLocationName
        };
        vm.Load();
        var window = new SearchLocationsWindow(vm);
        // Bindings on a window that is never shown are applied by the dispatcher; let it run before asserting.
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        return window;
    }
}
