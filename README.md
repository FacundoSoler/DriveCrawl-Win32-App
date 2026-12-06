# DriveCrawl

DriveCrawl is a Windows desktop app that searches files across the folders and drives you choose,
including external drives. It finds duplicates, filters videos by resolution, bitrate and duration,
shows thumbnails, and can open, move or delete the files it finds.

## Requirements

- Windows 10 or 11.
- To run a build: the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
- To build from source: the .NET 10 SDK.

SQLite ships inside DriveCrawl, so there is nothing else to install.

## Build and run from source

```powershell
dotnet build "DriveCrawl Win32 App.slnx"
dotnet run --project "DriveCrawl Win32 App.csproj"
dotnet test --solution "DriveCrawl Win32 App.slnx"
```

On first launch DriveCrawl asks where to keep your library, then opens **Search locations** so you can
add the folders and drives to search. If a library already exists in a `Database` folder next to DriveCrawl.exe,
DriveCrawl uses it without asking.

## Where your library lives

Your library is a single SQLite file, `MediaLibrary.db`. It stores your search locations.
DriveCrawl creates it on first launch and upgrades it automatically when a new version changes its structure.

| Option | Path | When to choose it |
|---|---|---|
| **In your Windows user profile** (default) | `%LocalAppData%\DriveCrawl\MediaLibrary.db` | Almost always. Rebuilding, updating, moving DriveCrawl or using another copy of the source keeps the same library. |
| Next to DriveCrawl (portable) | `<DriveCrawl folder>\Database\MediaLibrary.db` | To carry DriveCrawl and its library on a USB drive. Deleting or replacing that folder, including a build's `bin` folder, deletes the library too. |

- **See where it is:** the path is shown at the top of **Search locations**, and in the **Library** button's tooltip in the status bar.
- **Open it in File Explorer:** **Open library folder** in Search locations, or **Library → Open library folder**.
- **Move it:** **Library → Change library location...** switches to the new place and restarts DriveCrawl.
  It copies your library there too (checked by default), and never overwrites a library that is already there.
- **If DriveCrawl can't write to the saved place** (for example, the portable copy now sits under Program Files),
  it says so and asks where to keep the library, offering to copy the old one across.
- **Backups:** before upgrading the library, DriveCrawl saves a copy beside it as `MediaLibrary.v<old version>.bak`.
  To restore one: close DriveCrawl, move or delete the current `MediaLibrary.db`, then copy the backup to `MediaLibrary.db`.
  If you then start the same version of DriveCrawl, it upgrades the restored copy again. To keep using the old
  library, run the older version of DriveCrawl, because newer libraries can't be opened by older versions.
- **Your choice of location** is saved in `%LocalAppData%\DriveCrawl\settings.json`.
- **Start fresh:** close DriveCrawl and delete `settings.json` and `MediaLibrary.db`, including any
  `Database\MediaLibrary.db` next to DriveCrawl.exe. You'll be asked again on the next launch.

The library holds your own folder paths, so it is never committed to this repository.
