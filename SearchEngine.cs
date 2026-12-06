using DriveCrawl_Win32_App.Models;
using Microsoft.Data.Sqlite;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using TagLib;

namespace DriveCrawl_Win32_App.Services
{
    public class SearchEngine
    {
        private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mkv", ".avi", ".mov", ".flv", ".wmv", ".webm", ".m4v", ".mpg", ".mpeg", ".3gp"
        };

        private static readonly HashSet<string> PhotoExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp", ".tiff", ".ico", ".heic"
        };

        private static readonly IReadOnlyDictionary<VideoFileKey, CachedVideo> NoCachedVideos =
            new Dictionary<VideoFileKey, CachedVideo>();

        private readonly VideoMetadataCache? _metadataCache;

        public SearchEngine(VideoMetadataCache? metadataCache = null)
        {
            _metadataCache = metadataCache;
        }

        public List<FileModel> Search(List<WatchedFolders> folders, string query, FileTypeFilter fileTypeFilter = FileTypeFilter.AllFiles, CancellationToken cancellationToken = default)
        {
            var results = new List<FileModel>();

            foreach (var folder in folders)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!Directory.Exists(folder.Path)) continue;

                try
                {
                    // EnumerateFiles es ideal para no saturar la RAM
                    var files = Directory.EnumerateFiles(folder.Path, $"*{query}*", SearchOption.AllDirectories);

                    foreach (var filePath in files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var info = new FileInfo(filePath);

                        if (!MatchesFileTypeFilter(info.Extension, fileTypeFilter))
                            continue;

                        var fileModel = new FileModel
                        {
                            FileName = info.Name,
                            FullPath = info.FullName,
                            Extension = info.Extension,
                            FileSize = info.Length,
                            CreatedAt = info.CreationTime,
                            ModifiedAt = info.LastWriteTime,
                            Priority = folder.Priority
                        };

                        results.Add(fileModel);
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    // Ignora carpetas protegidas (como System Volume Information)
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error en {folder.Path}: {ex.Message}");
                }
            }

            return results;
        }

        public async Task HydrateVideoMetadataAsync(IEnumerable<FileViewModel> files, IReadOnlyList<WatchedFolders> folders, CancellationToken token)
        {
            // Process in parallel with a sensible degree of concurrency to avoid thrashing HDDs
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount / 2,
                CancellationToken = token
            };

            await Task.Run(() =>
            {
                // The database stays outside the parallel loop: one read before it, one write after it.
                var cachedVideos = LoadCachedVideos(folders);
                var freshlyRead = new ConcurrentBag<CachedVideo>();

                try
                {
                    Parallel.ForEach(files, options, file => HydrateFile(file, folders, cachedVideos, freshlyRead));
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // Stopping a search is a normal outcome: keep the metadata read so far and let the caller check the token.
                }

                SaveFreshlyReadVideos(freshlyRead);
            });
        }

        private IReadOnlyDictionary<VideoFileKey, CachedVideo> LoadCachedVideos(IReadOnlyList<WatchedFolders> folders)
        {
            if (_metadataCache is null)
                return NoCachedVideos;

            try
            {
                return _metadataCache.Load(folders.Select(f => f.Id));
            }
            catch (SqliteException ex)
            {
                // A broken cache must not break the search: every video is simply read with TagLib.
                Debug.WriteLine($"Video metadata cache could not be read: {ex.Message}");
                return NoCachedVideos;
            }
        }

        private static void HydrateFile(FileViewModel file, IReadOnlyList<WatchedFolders> folders,
            IReadOnlyDictionary<VideoFileKey, CachedVideo> cachedVideos, ConcurrentBag<CachedVideo> freshlyRead)
        {
            VideoFileKey? key = VideoFileKey.ForPath(file.FullPath, folders);
            long modifiedUtcTicks = file.ModifiedAt.ToUniversalTime().Ticks;

            if (key is { } cacheKey &&
                cachedVideos.TryGetValue(cacheKey, out var cached) &&
                cached.IsCurrentFor(file.FileSize, modifiedUtcTicks))
            {
                ApplyVideoProperties(file, cached.Properties);
                return;
            }

            var properties = ReadVideoProperties(file.FullPath);
            if (properties is null)
                return;

            ApplyVideoProperties(file, properties);
            if (key is { } newKey)
                freshlyRead.Add(new CachedVideo(newKey, file.FileSize, modifiedUtcTicks, properties));
        }

        private static void ApplyVideoProperties(FileViewModel file, VideoProperties properties)
        {
            if (properties.Duration.TotalSeconds <= 0)
                return;

            file.Duration = properties.Duration;
            file.BitrateKbps = (int)((file.FileSize * 8) / (properties.Duration.TotalSeconds * 1000));
            file.VideoHeight = properties.Height;
            file.VideoWidth = properties.Width;
        }

        private static VideoProperties? ReadVideoProperties(string fullPath)
        {
            try
            {
                using var tfile = TagLib.File.Create(fullPath);
                return new VideoProperties(tfile.Properties.Duration, tfile.Properties.VideoWidth, tfile.Properties.VideoHeight);
            }
            catch
            {
                // Ignore locked/corrupted. Not cached either: a locked file may be readable next time.
                return null;
            }
        }

        private void SaveFreshlyReadVideos(ConcurrentBag<CachedVideo> freshlyRead)
        {
            if (_metadataCache is null)
                return;

            try
            {
                _metadataCache.Save(freshlyRead.ToList());
            }
            catch (SqliteException ex)
            {
                Debug.WriteLine($"Video metadata cache could not be saved: {ex.Message}");
            }
        }

        internal static bool MatchesFileTypeFilter(string extension, FileTypeFilter filter)
        {
            return filter switch
            {
                FileTypeFilter.AllFiles => true,
                FileTypeFilter.Videos => VideoExtensions.Contains(extension),
                FileTypeFilter.Photos => PhotoExtensions.Contains(extension),
                FileTypeFilter.Other => !VideoExtensions.Contains(extension) && !PhotoExtensions.Contains(extension),
                _ => true
            };
        }
    }
}