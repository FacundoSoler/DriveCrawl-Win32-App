-- Redefines Files as a cache of video metadata, keyed by watched folder and path relative to its root,
-- so a drive-letter change still matches. Nothing ever read or wrote Files, Tags or FileTags, so dropping
-- them loses no data.
-- Foreign keys are on and cannot be turned off inside the migration transaction: drop child tables
-- before their parents so no drop can cascade or fail.

DROP TABLE IF EXISTS FileTags;
DROP TABLE IF EXISTS Files;

-- RelativePath is NOCASE because Windows paths are case-insensitive (see SearchLocationRules).
-- ModifiedUtcTicks holds LastWriteTimeUtc.Ticks, so a cached row is valid only on an exact match.
CREATE TABLE Files (
    Id               INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    WatchedFolderId  INTEGER NOT NULL REFERENCES WatchedFolders (Id) ON DELETE CASCADE,
    RelativePath     TEXT    NOT NULL COLLATE NOCASE,
    FileSize         INTEGER NOT NULL,
    ModifiedUtcTicks INTEGER NOT NULL,
    UNIQUE (WatchedFolderId, RelativePath)
);

-- No bitrate column: it is derived from FileSize and the duration.
CREATE TABLE VideoMetadata (
    FileId        INTEGER NOT NULL PRIMARY KEY REFERENCES Files (Id) ON DELETE CASCADE,
    DurationTicks INTEGER NOT NULL,
    Width         INTEGER NOT NULL,
    Height        INTEGER NOT NULL
);

CREATE TABLE FileTags (
    FileId INTEGER NOT NULL,
    TagId  INTEGER NOT NULL,
    PRIMARY KEY (FileId, TagId),
    FOREIGN KEY (FileId) REFERENCES Files (Id) ON DELETE CASCADE,
    FOREIGN KEY (TagId)  REFERENCES Tags (Id)  ON DELETE CASCADE
);
