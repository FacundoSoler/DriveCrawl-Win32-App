using System.Windows;
using DriveCrawl_Win32_App.Data;
using DriveCrawl_Win32_App.Services;
using DriveCrawl_Win32_App.ViewModels;

namespace DriveCrawl_Win32_App.Views
{
    /// <summary>
    /// Opens the Search Locations dialog with its dependencies wired up, including the library it reads from.
    /// </summary>
    public class SearchLocationsPrompt
    {
        private readonly ISearchLocationStore _store;
        private readonly IUserDialogs _dialogs;
        private readonly IFolderPicker _folderPicker;
        private readonly IPathProbe _pathProbe;
        private readonly DataLocationService _dataLocations;
        private readonly DataLocationPrompt _locationPrompt;

        public SearchLocationsPrompt(ISearchLocationStore store, IUserDialogs dialogs, IFolderPicker folderPicker, IPathProbe pathProbe,
            DataLocationService dataLocations, DataLocationPrompt locationPrompt)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
            _folderPicker = folderPicker ?? throw new ArgumentNullException(nameof(folderPicker));
            _pathProbe = pathProbe ?? throw new ArgumentNullException(nameof(pathProbe));
            _dataLocations = dataLocations ?? throw new ArgumentNullException(nameof(dataLocations));
            _locationPrompt = locationPrompt ?? throw new ArgumentNullException(nameof(locationPrompt));
        }

        /// <returns>True when the user saved changes, so the caller should reload its list.</returns>
        public bool TryManage(Window owner)
        {
            var viewModel = CreateViewModel();
            viewModel.Load();

            var window = new SearchLocationsWindow(viewModel) { Owner = owner };
            window.ChangeLibraryLocationRequested += (_, _) => ChangeLibraryLocation(window, viewModel);
            return window.ShowDialog() == true;
        }

        private SearchLocationsViewModel CreateViewModel() =>
            new(_store, _dialogs, _folderPicker, _pathProbe)
            {
                LibraryPath = _dataLocations.CurrentDatabasePath ?? string.Empty,
                LibraryLocationName = _dataLocations.CurrentLocation is { } location ? DataLocationViewModel.TitleOf(location) : string.Empty
            };

        private void ChangeLibraryLocation(Window window, SearchLocationsViewModel viewModel)
        {
            // The app restarts on the new library, so unsaved edits here would be lost silently.
            if (!viewModel.ConfirmDiscardChanges() || !_locationPrompt.TryChangeLocation(window))
                return;

            // Edits were already discarded; reloading keeps the closing check from asking a second time.
            viewModel.Load();
            AppRestarter.Restart();
        }
    }
}
