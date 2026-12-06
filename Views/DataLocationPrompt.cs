using System.IO;
using System.Windows;
using DriveCrawl_Win32_App.Models;
using DriveCrawl_Win32_App.Services;
using DriveCrawl_Win32_App.ViewModels;
using Microsoft.Data.Sqlite;

namespace DriveCrawl_Win32_App.Views
{
    /// <summary>
    /// UI flow around <see cref="DataLocationService"/>: shows the location dialog and reports the outcome to the user.
    /// </summary>
    public class DataLocationPrompt
    {
        private const string DialogTitle = "Library Location";

        private readonly DataLocationService _service;
        private readonly IUserDialogs _dialogs;

        public DataLocationPrompt(DataLocationService service, IUserDialogs dialogs)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        }

        public DataLocation? AskOnFirstRun()
        {
            ExplainUnwritableLocation();

            var viewModel = new DataLocationViewModel(_service, DataLocationPromptMode.FirstRun);
            if (new DataLocationWindow(viewModel).ShowDialog() != true || viewModel.SelectedLocation is not { } chosen)
                return null;

            ApplyInitialChoice(chosen, viewModel.ShowCopyOption && viewModel.CopyCurrentLibrary);
            return chosen;
        }

        /// <returns>True when the location changed and the app must restart to use it.</returns>
        public bool TryChangeLocation(Window owner)
        {
            var viewModel = new DataLocationViewModel(_service, DataLocationPromptMode.Change);
            var window = new DataLocationWindow(viewModel) { Owner = owner, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            if (window.ShowDialog() != true || viewModel.SelectedLocation is not { } target)
                return false;

            try
            {
                // Pooled connections keep the current database file open; release them before copying it.
                SqliteConnection.ClearAllPools();
                var result = _service.ChangeLocation(target, viewModel.CopyCurrentLibrary);
                ReportExistingTargetLibrary(result, target);
                return result != LocationChangeResult.Unchanged;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(owner, $"The library could not be copied to the new location:\n\n{ex.Message}",
                    "Change Library Location", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        internal void ExplainUnwritableLocation()
        {
            if (_service.UnwritableLocation is not { } unwritable) return;

            _dialogs.Notify(
                $"DriveCrawl can't write to its library at:\n{_service.GetDatabasePath(unwritable)}\n\n" +
                "Choose where to keep your library from now on. Nothing at the old location was changed or deleted.",
                DialogTitle, MessageBoxImage.Warning);
        }

        internal void ApplyInitialChoice(DataLocation chosen, bool copyUnwritableLibrary)
        {
            try
            {
                var result = _service.ChooseInitialLocation(chosen, copyUnwritableLibrary);
                ReportExistingTargetLibrary(result, chosen);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The choice still stands: the user picked a working location, and the old library stays where it was.
                _service.SaveChoice(chosen);
                _dialogs.Notify(
                    "Your library could not be copied, so DriveCrawl will start with an empty library at:\n" +
                    $"{_service.GetDatabasePath(chosen)}\n\n{ex.Message}",
                    DialogTitle, MessageBoxImage.Warning);
            }
        }

        private void ReportExistingTargetLibrary(LocationChangeResult result, DataLocation target)
        {
            if (result != LocationChangeResult.TargetAlreadyHadLibrary) return;

            _dialogs.Notify(
                $"A library already exists at:\n{_service.GetDatabasePath(target)}\n\n" +
                "DriveCrawl will use that library. Nothing was overwritten, and your previous library was left untouched.",
                DialogTitle, MessageBoxImage.Information);
        }
    }
}
