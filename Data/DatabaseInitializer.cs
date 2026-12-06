using System.IO;
using Microsoft.Data.Sqlite;

namespace DriveCrawl_Win32_App.Data
{
    /// <summary>
    /// Creates the database file if needed and upgrades it to the latest embedded schema.
    /// Runs once at startup, before any window queries the database.
    /// </summary>
    public static class DatabaseInitializer
    {
        public static void Initialize(string databasePath)
        {
            // Checked before the migrator opens a connection, because opening one creates the file.
            bool hasExistingLibrary = HasContent(databasePath);
            DatabaseLocation.EnsureDirectoryExists(databasePath);

            var migrator = new SchemaMigrator(
                DatabaseLocation.BuildConnectionString(databasePath),
                EmbeddedSchemaMigrations.Load());

            if (hasExistingLibrary)
                BackUpIfMigrationsArePending(databasePath, migrator);

            migrator.MigrateToLatest();
        }

        public static string GetBackupPath(string databasePath, int schemaVersion) =>
            Path.ChangeExtension(databasePath, $".v{schemaVersion}.bak");

        private static bool HasContent(string databasePath)
        {
            var file = new FileInfo(databasePath);
            return file.Exists && file.Length > 0;
        }

        private static void BackUpIfMigrationsArePending(string databasePath, SchemaMigrator migrator)
        {
            int currentVersion = migrator.GetCurrentVersion();
            if (currentVersion >= migrator.LatestVersion)
                return;

            // The version check leaves a pooled connection holding the file; release it so the copy isn't blocked.
            SqliteConnection.ClearAllPools();
            // A failed copy throws on purpose: the app stops with a Library Error rather than upgrading without a way back.
            File.Copy(databasePath, GetBackupPath(databasePath, currentVersion), overwrite: true);
        }
    }
}
