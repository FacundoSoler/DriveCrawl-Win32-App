using System.IO;
using DriveCrawl_Win32_App.Data;
using DriveCrawl_Win32_App.Models;

namespace DriveCrawl_Win32_App.Services
{
    public enum LocationChangeResult
    {
        Unchanged,
        Copied,
        SwitchedWithoutCopy,
        TargetAlreadyHadLibrary
    }

    /// <summary>
    /// Decides where the library database lives: remembers the user's choice, adopts pre-existing libraries,
    /// and switches locations (optionally copying the current library across).
    /// </summary>
    public class DataLocationService
    {
        private readonly DataLocationPaths _paths;
        private readonly AppSettingsStore _settingsStore;
        private readonly Func<string, bool> _canWriteToDirectory;

        public DataLocation? CurrentLocation { get; private set; }

        public string? CurrentDatabasePath => CurrentLocation is { } location ? GetDatabasePath(location) : null;

        /// <summary>
        /// The saved or existing location that <see cref="TryResolveWithoutAsking"/> skipped because DriveCrawl can't write there.
        /// </summary>
        public DataLocation? UnwritableLocation { get; private set; }

        public DataLocationService(DataLocationPaths paths, AppSettingsStore settingsStore, Func<string, bool> canWriteToDirectory)
        {
            _paths = paths ?? throw new ArgumentNullException(nameof(paths));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
            _canWriteToDirectory = canWriteToDirectory ?? throw new ArgumentNullException(nameof(canWriteToDirectory));
        }

        public static DataLocationService ForCurrentUser()
        {
            var paths = DataLocationPaths.ForCurrentUser();
            return new DataLocationService(paths, new AppSettingsStore(paths.SettingsFilePath), DirectoryWriteProbe.CanWriteTo);
        }

        public string GetDatabasePath(DataLocation location) => _paths.GetDatabasePath(location);

        public bool IsAvailable(DataLocation location) =>
            _canWriteToDirectory(Path.GetDirectoryName(GetDatabasePath(location))!);

        public bool HasLibraryAt(DataLocation location) => File.Exists(GetDatabasePath(location));

        /// <summary>
        /// Returns the location to use without asking the user, or null when the user must choose
        /// (first run, or the known location can't be written to).
        /// </summary>
        public DataLocation? TryResolveWithoutAsking()
        {
            UnwritableLocation = null;
            var settings = _settingsStore.Load();
            if ((settings?.DataLocation ?? FindLibraryFromBeforeTheChoice()) is not { } location)
                return null;

            // A library the app can't write to fails at startup and the app quits, so let the user pick again instead.
            // The probe costs one tiny temp file per launch; a writable folder holding a read-only file still fails later, which is accepted.
            if (!IsAvailable(location))
            {
                UnwritableLocation = location;
                return null;
            }

            if (settings is null)
                SaveChoice(location);

            CurrentLocation = location;
            return location;
        }

        public void SaveChoice(DataLocation location)
        {
            _settingsStore.Save(new AppSettings(location));
            CurrentLocation = location;
        }

        /// <summary>
        /// Saves the location picked when none could be used without asking. If the known location was unwritable,
        /// its library can still be read, so it is copied across when requested.
        /// </summary>
        public LocationChangeResult ChooseInitialLocation(DataLocation target, bool copyUnwritableLibrary)
        {
            var result = UnwritableLocation is { } unwritable
                ? CopyLibraryIfRequested(unwritable, target, copyUnwritableLibrary)
                : LocationChangeResult.SwitchedWithoutCopy;

            SaveChoice(target);
            return result;
        }

        public LocationChangeResult ChangeLocation(DataLocation target, bool copyCurrentLibrary)
        {
            if (CurrentLocation is not { } current)
                throw new InvalidOperationException("The current data location has not been resolved yet.");

            if (current == target)
                return LocationChangeResult.Unchanged;

            var result = CopyLibraryIfRequested(current, target, copyCurrentLibrary);
            SaveChoice(target);
            return result;
        }

        // Installs that predate the location choice already keep their library next to the exe; adopt it instead of prompting.
        private DataLocation? FindLibraryFromBeforeTheChoice() =>
            HasLibraryAt(DataLocation.AppFolder) ? DataLocation.AppFolder : null;

        private LocationChangeResult CopyLibraryIfRequested(DataLocation current, DataLocation target, bool copyCurrentLibrary)
        {
            if (!copyCurrentLibrary || !HasLibraryAt(current))
                return LocationChangeResult.SwitchedWithoutCopy;

            // Never overwrite: a library already at the target may hold data the user wants to keep.
            if (HasLibraryAt(target))
                return LocationChangeResult.TargetAlreadyHadLibrary;

            string targetPath = GetDatabasePath(target);
            DatabaseLocation.EnsureDirectoryExists(targetPath);
            File.Copy(GetDatabasePath(current), targetPath);
            return LocationChangeResult.Copied;
        }
    }
}
