using System.IO;

namespace DriveCrawl_Win32_App.Models
{
    /// <summary>
    /// Identifies a file by its watched folder and its path relative to that folder's root,
    /// so the key survives a drive-letter change. Paths compare case-insensitively, as Windows does.
    /// </summary>
    public readonly record struct VideoFileKey(int WatchedFolderId, string RelativePath)
    {
        public bool Equals(VideoFileKey other) =>
            WatchedFolderId == other.WatchedFolderId &&
            string.Equals(RelativePath, other.RelativePath, StringComparison.OrdinalIgnoreCase);

        public override int GetHashCode() =>
            HashCode.Combine(WatchedFolderId, StringComparer.OrdinalIgnoreCase.GetHashCode(RelativePath));

        // Search locations never overlap (SearchLocationRules), so at most one folder contains the file.
        public static VideoFileKey? ForPath(string fullPath, IEnumerable<WatchedFolders> folders)
        {
            foreach (var folder in folders)
            {
                // A blank path (a legacy or hand-edited row) would make GetRelativePath throw.
                if (string.IsNullOrWhiteSpace(folder.Path))
                    continue;

                string relativePath = Path.GetRelativePath(folder.Path, fullPath);
                if (IsBelowRoot(relativePath))
                    return new VideoFileKey(folder.Id, relativePath);
            }

            return null;
        }

        private static bool IsBelowRoot(string relativePath) =>
            !Path.IsPathRooted(relativePath) &&
            relativePath != "." &&
            relativePath != ".." &&
            !relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    public record VideoProperties(TimeSpan Duration, int Width, int Height);

    public record CachedVideo(VideoFileKey Key, long FileSize, long ModifiedUtcTicks, VideoProperties Properties)
    {
        public bool IsCurrentFor(long fileSize, long modifiedUtcTicks) =>
            FileSize == fileSize && ModifiedUtcTicks == modifiedUtcTicks;
    }
}
