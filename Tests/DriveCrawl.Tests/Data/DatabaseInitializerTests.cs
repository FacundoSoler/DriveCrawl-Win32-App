using DriveCrawl.Tests.TestSupport;
using DriveCrawl_Win32_App.Data;
using Microsoft.Data.Sqlite;

namespace DriveCrawl.Tests.Data;

public sealed class DatabaseInitializerTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly string _databasePath;
    private readonly string _connectionString;

    public DatabaseInitializerTests()
    {
        _databasePath = Path.Combine(_temp.Path, DatabaseLocation.DatabaseFileName);
        // Pooling off so the test's own connections release the temp file; Initialize pools, hence ClearAllPools below.
        _connectionString = DatabaseLocation.BuildConnectionString(_databasePath) + ";Pooling=False";
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        _temp.Dispose();
    }

    [Fact]
    public void Initialize_MissingDirectory_CreatesTheDirectoryAndDatabase()
    {
        string nestedPath = Path.Combine(_temp.Path, "new", "folder", DatabaseLocation.DatabaseFileName);

        Initialize(nestedPath);

        File.Exists(nestedPath).ShouldBeTrue();
    }

    [Fact]
    public void Initialize_ExistingDatabaseWithPendingMigrations_BacksUpThePreMigrationFile()
    {
        CreateDatabaseAtVersion(1);
        byte[] beforeMigration = File.ReadAllBytes(_databasePath);

        Initialize(_databasePath);

        File.ReadAllBytes(DatabaseInitializer.GetBackupPath(_databasePath, 1)).ShouldBe(beforeMigration);
    }

    [Fact]
    public void Initialize_ExistingDatabaseWithPendingMigrations_UpgradesItToTheLatestVersion()
    {
        CreateDatabaseAtVersion(1);

        Initialize(_databasePath);

        CreateMigrator().GetCurrentVersion().ShouldBe(CreateMigrator().LatestVersion);
    }

    [Fact]
    public void Initialize_ExistingBackupOfTheSameVersion_IsReplacedWithTheLatestCopy()
    {
        CreateDatabaseAtVersion(1);
        string backupPath = DatabaseInitializer.GetBackupPath(_databasePath, 1);
        File.WriteAllText(backupPath, "stale backup");

        Initialize(_databasePath);

        new FileInfo(backupPath).Length.ShouldBeGreaterThan("stale backup".Length);
    }

    [Fact]
    public void Initialize_NewDatabase_CreatesNoBackup()
    {
        Initialize(_databasePath);

        BackupFiles().ShouldBeEmpty();
    }

    [Fact]
    public void Initialize_EmptyDatabaseFile_CreatesNoBackup()
    {
        File.WriteAllBytes(_databasePath, Array.Empty<byte>());

        Initialize(_databasePath);

        BackupFiles().ShouldBeEmpty();
    }

    [Fact]
    public void Initialize_UpToDateDatabase_CreatesNoBackup()
    {
        CreateMigrator().MigrateToLatest();

        Initialize(_databasePath);

        BackupFiles().ShouldBeEmpty();
    }

    [Fact]
    public void Initialize_DatabaseNewerThanTheApp_ThrowsWithoutBackup()
    {
        CreateMigrator().MigrateToLatest();
        SetUserVersion(CreateMigrator().LatestVersion + 1);

        Should.Throw<InvalidOperationException>(() => Initialize(_databasePath));

        BackupFiles().ShouldBeEmpty();
    }

    [Fact]
    public void GetBackupPath_NamesTheBackupAfterTheSchemaVersion_BesideTheDatabase()
    {
        DatabaseInitializer.GetBackupPath(@"C:\Data\MediaLibrary.db", 2).ShouldBe(@"C:\Data\MediaLibrary.v2.bak");
    }

    private static void Initialize(string databasePath)
    {
        try
        {
            DatabaseInitializer.Initialize(databasePath);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    private SchemaMigrator CreateMigrator() => new(_connectionString, EmbeddedSchemaMigrations.Load());

    private void CreateDatabaseAtVersion(int version) =>
        new SchemaMigrator(_connectionString, EmbeddedSchemaMigrations.Load().Take(version).ToList()).MigrateToLatest();

    private void SetUserVersion(int version)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA user_version = {version};";
        command.ExecuteNonQuery();
    }

    private string[] BackupFiles() => Directory.GetFiles(_temp.Path, "*.bak");
}
