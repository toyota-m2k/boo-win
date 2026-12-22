# ButlerDeck

**English** | [日本語](README.ja.md)

ButlerDeck is a Windows player app that plays the videos, music, and photos served by a media server on your home LAN.
It works as a client for [DukeBox](https://github.com/toyota-m2k/boo-dukebox), so you can check on your PC what is actually being served. It also works as a player for [BooTube](https://github.com/toyota-m2k/ytplayer), which uses the same protocol.

It also includes simple video editing (trimming, rotation, and transcoding) for preparing the media files you want to serve.

## Features

### Player

- **Registering and discovering servers** — Register a server by address, or discover servers on the LAN over mDNS (`_booapi._tcp`). Both HTTP and HTTPS are supported.
- **Playing video, audio, and photos** — ButlerDeck shows the server's media list, plays video and audio, and displays photos. Photos can be shown as a slide show.
- **Filtering and sorting** — Filter by type (Video / Audio / Photo), rating, mark, date range, and text, and sort the list.
- **Editing properties** — If the server allows it, you can change the name, label, rating, mark, and category.
- **Chapters** — Move between chapters, and skip the chapters marked to be skipped. If the server allows it, you can edit chapters.
- **Remembering playback state** — For each server, ButlerDeck remembers the last item and position played, the filter, the sort order, and the slide show settings.

### Editor

- **Trimming** — Divide a video with chapters, mark the sections you do not need as skipped, and export only the sections you want.
- **Rotation** — Rotate the picture left or right in 90-degree steps.
- **Transcoding** — Re-encode with a chosen maximum resolution, maximum frame rate, bitrate, CRF, and codec. FFmpeg can be used as well as the encoder built into Windows.
- **Edit sessions** — The editing state (chapters and conversion settings) is saved per file, so you can resume later.
- **Importing from Google Photos (experimental)** — Download a video selected in Google Photos and edit it. This is an experimental feature.

## Supported servers

ButlerDeck connects to servers that support the BooTube protocol (a REST API).

| Server | Description |
|---|---|
| [DukeBox](https://github.com/toyota-m2k/boo-dukebox) | Serves the media files (videos, music, and photos) in folders on your PC |
| [BooTube](https://github.com/toyota-m2k/ytplayer) | Shares videos obtained from YouTube on your home LAN (an experimental implementation) |

## Players for other platforms

These player apps connect to the same servers.

| App | Platform | Description |
|---|---|---|
| [BooDroid](https://github.com/toyota-m2k/boodroid) | Android | Player app for Android |
| [BooTauri2](https://github.com/toyota-m2k/boo-tauri2) | Windows / Mac / iOS / Android | Cross-platform player (experimental) |

## Requirements

- Windows 10 version 1809 (build 17763) or later / Windows 11
- x64 / x86 / ARM64

The .NET runtime and the Windows App SDK are bundled with the app, so you do not need to install them separately.

## Installation

Download one of the following from [Releases](https://github.com/toyota-m2k/boo-win/releases) and install it.

| Format | File | Notes |
|---|---|---|
| MSI | `ButlerDeck-<version>-<arch>.msi` | Regular installer |
| MSIX | `ButlerDeck_<version>_<arch>.zip` | For sideloading. Extract it and run the bundled `Install.ps1` (installs the certificate and the package) |

## Usage

The entry page opens when you start the app. Choose a server under **Player** on the left, or a file to edit under **Editor** on the right.

### Using it as a player

#### 1. Register a server

Register the servers you connect to under **Hosts**.

- **Add Host** (`+`) — Enter the name (Name), address (Address), port (Port), and whether to use HTTPS (Use SSL).
- **Discover Host** — Search for servers on the LAN over mDNS and register the ones found. mDNS advertising must be enabled on the server.

Hover over a registered server to show its Edit and Delete buttons.

#### 2. Open the player

Select a server and press **Open Player** (or double-click it) to open the player page and load the media list.
With **Auto Start** on, the player opens automatically with the last server the next time you start the app.

#### 3. Play

- Select an item in the list to play it (photos are displayed). **Previous Item** / **Next Item** move between items, and **Previous Chapter** / **Next Chapter** move between chapters.
- The filter bar filters by type, rating, mark, date range, and text. **Sort** chooses the sort key and direction.
- With **Slide Show** on, photos are shown one after another at a fixed interval.
- **Properties** shows and edits the properties of the selected item.
- **Player Only** hides the list and other panels and shows only the player (press Esc to return).
- **Show Log** opens the log window.
- **Back** returns to the entry page.

### Using it as an editor

#### 1. Open a file

Open the file to edit under **Editor** on the entry page.

- **Open Local File** (`+`) — Choose a video file on your PC.
- **Open Google Photo** (experimental) — Choose a video in the Google Photos picker, then download and open it. The first time, you need to allow access to your Google account in the browser.

Opened files are listed under **Files** as edit sessions. Select one and press **Open Editor** to resume editing.

With the MSIX version, you can also open a video file (`.mp4` `.m4v` `.mov` `.wmv` `.avi` `.mkv`) in ButlerDeck from "Open with" in Explorer.

#### 2. Edit

- **Trimming** — Press **Add Chapter** at the boundaries of the sections you want to keep, then mark the chapters of the unwanted sections with **Skip Chapter**. Skipped sections are not exported. **Undo** / **Redo** undo and redo these operations.
- **Rotation** — **Rotate Left** / **Rotate Right** rotate the picture.
- **Conversion settings** — Open the settings panel with **Show editor panel** and specify the following.

  | Item | Description |
  |---|---|
  | Use FFMpeg | Encode with FFmpeg (when off, the encoder built into Windows is used) |
  | Max Resolution | Maximum resolution. Larger pictures are scaled down |
  | Max Frame Rate | Maximum frame rate |
  | Max Bitrate / Auto Bitrate | Maximum bitrate (when using the built-in encoder). With Auto Bitrate, it is chosen automatically according to the quality (Low / Std / High) |
  | CRF | Quality setting (when using FFmpeg) |
  | Codec | Codec of the output video |

  **Save settings as default** saves the current settings as the defaults. **Media information** shows information about the original file.

#### 3. Export

Press **Convert** and choose a destination to export an MP4 file with the trimming, rotation, and conversion settings applied.
If you choose the same location as the original file, ButlerDeck asks after exporting whether to replace the original file.

Put the exported file in a folder registered with DukeBox and it is served as is.

#### 4. Finish editing

When you close the editor, choose one of the following.

| Option | Behavior |
|---|---|
| Exit (Keep Session) | Close and keep the editing state. You can resume later from **Files** |
| Exit (End Session) | Close and discard the edit session |
| Open Next Session | Discard this session and open another one |

#### Keyboard shortcuts

The following keys work in the editor. Press F1 to show the full key map.

| Key | Action |
|---|---|
| S | Play / pause |
| ← / → | Seek back / forward 0.2 seconds |
| D / G | Seek back / forward 1 second |
| F (while held) / Shift+F | Super high speed / high speed playback |
| Home | Go to the beginning |
| B / Ctrl+B | Add / remove a chapter |
| V | Toggle chapter skip |
| U / I / Y | Begin / commit / cancel a range to cut |
| J / K | Cut everything before / after the current position |
| Ctrl+Z / Ctrl+Shift+Z | Undo / redo |

### Using FFmpeg (optional)

To use FFmpeg for conversion, specify the location of `ffmpeg.exe` in **Setup FFMpeg Path** on the settings panel (an FFmpeg on your PATH can also be used).
FFmpeg is not bundled with ButlerDeck.

## Where data is stored

Settings, edit sessions, and the cache of downloaded files (the `cache` folder) are stored in the following location.

| Installation format | Location |
|---|---|
| MSI | `%LOCALAPPDATA%\ButlerDeck` |
| MSIX | The package's local data folder |

## Building

### Prerequisites

- Visual Studio 2026 (with the "WinUI application development" workload)
- .NET 10 SDK

### Steps

ButlerDeck references the shared library [win-boo-lib](https://github.com/toyota-m2k/win-boo-lib) as a Git submodule, so clone the repository together with its submodules.

```powershell
git clone --recurse-submodules https://github.com/toyota-m2k/boo-win.git
```

If you have already cloned it and the submodule is empty, run the following.

```powershell
git submodule update --init
```

Open `boo-win.slnx` in Visual Studio, set `boo-win` as the startup project, then build and run.

### Setting up Google Photos integration

> [!NOTE]
> Google Photos integration is an experimental feature. It may change or be removed in the future.

To use the import from Google Photos, create an OAuth client (desktop app) in Google Cloud, enable the Photos Picker API, and supply the client ID and secret at build time.

- Copy `boo-win\secrets.props.sample` to `boo-win\secrets.props` and set the values (`secrets.props` is not tracked by Git)
- Or set the environment variables `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET`

If neither is set, the build shows a warning. Everything other than Google Photos integration still works.

### Creating installers

The scripts in the `installer` folder create the distribution packages. The output goes to `installer\out`.

| Script | Description |
|---|---|
| `make-all.ps1` | Runs the version update, MSIX creation, and MSI creation in one go |
| `update-version.ps1` | Bumps the version in `Package.appxmanifest` and applies it to `boo-win.csproj` |
| `make-package.ps1` | Creates the MSIX package for sideloading (ZIP) |
| `make-msi.ps1` | Creates the MSI installer (uses WiX Toolset) |

```powershell
.\installer\make-all.ps1                # x64
.\installer\make-all.ps1 -Arch arm64    # ARM64
.\installer\make-all.ps1 -SyncOnly      # Build without bumping the version
```

## Project structure

```plaintext
boo-win/                The app (WinUI 3) → ButlerDeck.exe
├─ DI/                  Services (server connection, settings, edit sessions, etc.)
├─ client/              BooTube protocol client
├─ model/               Data model (media, chapters, filters, edit sessions, etc.)
└─ view/                Pages, dialogs, parts, and view models
UnitMSTest/             Unit tests (MSTest)
UnitTest/               Unit tests (WinUI test app)
external/win-boo-lib/   Shared library (submodule)
installer/              MSI / MSIX build scripts
```

### Main libraries

- [Windows App SDK](https://github.com/microsoft/WindowsAppSDK) (WinUI 3)
- [Windows Community Toolkit](https://github.com/CommunityToolkit/Windows)
- [Win2D](https://github.com/microsoft/Win2D)
- [ReactiveProperty](https://github.com/runceel/ReactiveProperty)
- [Google APIs Client Library for .NET](https://github.com/googleapis/google-api-dotnet-client)

## License

ButlerDeck is released under the [GNU General Public License v3.0](LICENSE).
