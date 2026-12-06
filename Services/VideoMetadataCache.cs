using Dapper;
using DriveCrawl_Win32_App.Models;
using Microsoft.Data.Sqlite;
using System.Diagnostics;

namespace DriveCrawl_Win32_App.Services
{
    /// <summary>
    /// Remembers the video metadata TagLib read, so later searches can skip files whose size and
    /// Date Modified haven't changed. It never decides which files exist: the live walk does.
    /// A database error never breaks a search: loading returns nothing, so every video is read with TagLib.
    /// </summary>
    public class VideoMetadataCache
    {
        private const string LoadSql = """
            SELECT f.WatchedFolderId, f.RelativePath, f.FileSize, f.ModifiedUtcTicks, v.DurationTicks, v.Width, v.Height
            FROM Files f
            JOIN VideoMetadata v ON v.FileId = f.Id
            WHERE f.WatchedFolderId IN @WatchedFolderIds
            ORDER BY f.Id;
            """;

        // Updating RelativePath too keeps the stored spelling in step with a rename that only changed case.
        private const string UpsertFileSql = """
            INSERT INTO Files (WatchedFolderId, RelativePath, FileSize, ModifiedUtcTicks)
            VALUES (@WatchedFolderId, @RelativePath, @FileSize, @ModifiedUtcTicks)
            ON CONFLICT (WatchedFolderId, RelativePath) DO UPDATE SET
                RelativePath = excluded.RelativePath,
                FileSize = excluded.FileSize,
                ModifiedUtcTicks = excluded.ModifiedUtcTicks
            RETURNING Id;
            """;

        private const string UpsertMetadataSql = """
            INSERT INTO VideoMetadata (FileId, DurationTicks, Width, Height)
            VALUES (@FileId, @DurationTicks, @Width, @Height)
            ON CONFLICT (FileId) DO UPDATE SET
                DurationTicks = excluded.DurationTicks,
                Width = excluded.Width,
                Height = excluded.Height;
            """;

        private readonly string _connectionString;

        public VideoMetadataCache(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string cannot be null or empty.", nameof(connectionString));

            _connectionString = connectionString;
        }

        public Dictionary<VideoFileKey, CachedVideo> Load(IEnumerable<int> watchedFolderIds)
        {
            try
            {
                return LoadFromDatabase(watchedFolderIds);
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine($"Video metadata cache could not be read: {ex.Message}");
                return new Dictionary<VideoFileKey, CachedVideo>();
            }
        }

        public void Save(IReadOnlyCollection<CachedVideo> videos)
        {
            if (videos.Count == 0)
                return;

            try
            {
                SaveToDatabase(videos);
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine($"Video metadata cache could not be saved: {ex.Message}");
            }
        }

        private Dictionary<VideoFileKey, CachedVideo> LoadFromDatabase(IEnumerable<int> watchedFolderIds)
        {
            using var connection = new SqliteConnection(_connectionString);
            var rows = connection.Query<CachedVideoRow>(LoadSql, new { WatchedFolderIds = watchedFolderIds.ToArray() });

            var cache = new Dictionary<VideoFileKey, CachedVideo>();
            foreach (var row in rows)
            {
                var video = row.ToCachedVideo();
                // NOCASE folds only ASCII, so two rows can differ only in non-ASCII case; ordered by Id, the newest wins.
                cache[video.Key] = video;
            }

            return cache;
        }

        private void SaveToDatabase(IReadOnlyCollection<CachedVideo> videos)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var transaction = connection.BeginTransaction();

            foreach (var video in videos)
            {
                Upsert(connection, transaction, video);
            }

            transaction.Commit();
        }

        private static void Upsert(SqliteConnection connection, SqliteTransaction transaction, CachedVideo video)
        {
            long fileId = connection.ExecuteScalar<long>(UpsertFileSql, new
            {
                video.Key.WatchedFolderId,
                video.Key.RelativePath,
                video.FileSize,
                video.ModifiedUtcTicks
            }, transaction);

            connection.Execute(UpsertMetadataSql, new
            {
                FileId = fileId,
                DurationTicks = video.Properties.Duration.Ticks,
                video.Properties.Width,
                video.Properties.Height
            }, transaction);
        }

        private sealed class CachedVideoRow
        {
            public int WatchedFolderId { get; set; }
            public string RelativePath { get; set; } = string.Empty;
            public long FileSize { get; set; }
            public long ModifiedUtcTicks { get; set; }
            public long DurationTicks { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }

            public CachedVideo ToCachedVideo() => new(
                new VideoFileKey(WatchedFolderId, RelativePath),
                FileSize,
                ModifiedUtcTicks,
                new VideoProperties(TimeSpan.FromTicks(DurationTicks), Width, Height));
        }
    }
}
