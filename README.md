<p align="center">
  <img src="docs/icon.png" width="128" height="128" alt="CatSit icon">
</p>

<h1 align="center">CatSit</h1>

<p align="center">
  Locks your keyboard and mouse when your cat walks across them, and shows an animated<br>
  pixel-art cat until you press a hotkey or click it away.
</p>

<p align="center">
  <a href="https://github.com/glvckoma/CatSit/releases/latest"><img src="https://img.shields.io/github/v/release/glvckoma/CatSit" alt="Latest release"></a>
  <a href="https://github.com/glvckoma/CatSit/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/glvckoma/CatSit/ci.yml?branch=main" alt="Build"></a>
  <img src="https://img.shields.io/badge/platform-Windows-0078D6" alt="Windows">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/glvckoma/CatSit" alt="License"></a>
</p>

![CatSit demo](docs/demo.gif)

## Contents

- [Features](#features)
- [Install](#install)
- [Getting unlocked](#getting-unlocked)
- [How detection works](#how-detection-works)
- [Settings](#settings)
- [Privacy](#privacy)
- [Known limitations](#known-limitations)
- [Build from source](#build-from-source)
- [Contributing](#contributing)
- [License](#license)

## Features

- **Spots a cat, not a typist.** Watches for paws mashing keys, sitting on the keyboard and batting the mouse, with one sensitivity slider from 1 to 10.
- **Learns from you.** Mark a trigger "Was a cat" or "Not a cat" and CatSit adjusts. The model runs on your PC.
- **Seven cats.** Orange Tabby, Gray Tabby, Tuxedo, Siamese, Black, White and Calico, or pick your own fur color.
- **Sounds.** Separate lock, cat and deterrent sounds, or your own `.wav` files.
- **Warn-only mode** and **pause in fullscreen** for when a lock would get in the way.
- **Small and self-contained.** No account, no telemetry and no third-party packages in the app.

## Install

Runs on 64-bit Windows 10 and 11. The .NET runtime is included.

1. Download the installer or the portable exe from the [latest release](https://github.com/glvckoma/CatSit/releases/latest).
2. Run it. CatSit lives in the system tray.
3. Tell your cat to have at it.

The files are not code signed, so Windows SmartScreen may show a blue "Windows protected your PC" box on first run. Click **More info**, then **Run anyway**. If you would rather not trust a stranger's binary, [build it yourself](#build-from-source).

| Unlocked | Locked |
|---|---|
| ![CatSit unlocked](docs/screenshots/main-unlocked.png) | ![CatSit locked](docs/screenshots/main-locked.png) |

## Getting unlocked

- **Press the hotkey.** It is `Ctrl+Alt+L` by default and you can change it.
- **Click the cat.** This works unless you turn click-to-dismiss off.
- **Wait.** An optional auto-unlock timer is in Settings > General. It is off by default.

`Ctrl+Alt+Delete` always works, because Windows reserves it and no app can block it.

## How detection works

| Signal | What it looks for |
|---|---|
| Paw cluster | Several neighboring keys held at once |
| Mash burst | Many different keys in a short window, mostly next to each other |
| Sustained hold | Two or more keys held down; more keys or neighboring keys trigger sooner |
| Click burst | Rapid mouse clicks within one second |
| Both buttons | Left and right mouse buttons held together, at sensitivity 4 and up |

Key combinations you mark "Not a cat" are ignored from then on. After at least six labels, including two cats and two false alarms, a small built-in classifier can also hold back similar patterns. Held-back events still appear in Activity, so you can correct them.

## Settings

| General | Detection |
|---|---|
| ![General settings](docs/screenshots/settings-general.png) | ![Detection settings](docs/screenshots/settings-detection.png) |
| What to lock, hotkey, start with Windows, close to tray, updates, unlock hint, auto-unlock timer and restore defaults. | Keyboard and mouse monitoring, warn-only mode, pause in fullscreen, learning and sensitivity. |

| Cat | Sounds |
|---|---|
| ![Cat settings](docs/screenshots/settings-cat.png) | ![Sounds settings](docs/screenshots/settings-sounds.png) |
| Breed, custom fur color, size, entry edge and sleep timer. | Volume, plus a picker, preview and file chooser for each kind of sound. |

**Activity** lists the last 50 triggers with editable feedback. Clear history removes the list and keeps what CatSit learned. Reset learned behavior does the opposite and marks the remaining triggers as unreviewed.

![Activity settings](docs/screenshots/settings-activity.png)

**Updates.** CatSit checks GitHub Releases once per launch unless you turn that off, and you can check by hand in Settings > General. When there is a new version it tells you and can open the release page. It never downloads or installs anything itself.

## Privacy

To notice a cat, CatSit has to watch input, so it installs global low-level keyboard and mouse hooks. Keyloggers use the same Windows feature, and it is fair to be wary of it. This is what CatSit does with it:

- **Ordinary typing is not saved.** Key and button events are turned into counts and timings in memory.
- **Triggers are saved.** When something looks like a cat, the names of the keys involved, the time and your feedback are kept for the last 50 triggers so you can review them.
- **Everything stays on your PC.** Settings, triggers and learned samples are in `%APPDATA%\CatSit`. The uninstaller asks whether to keep or delete that folder.
- **One network request.** The app only contacts GitHub, for the update check above.
- **One registry entry.** The app only writes the Start with Windows entry, and only when you turn it on.

The code is in [src/CatSit.Core/Detection](src/CatSit.Core/Detection) and [src/CatSit/Interop](src/CatSit/Interop) if you want to read it yourself.

## Known limitations

- Windows opened as administrator may not be blocked, because CatSit runs without elevation.
- Input generated by other software, such as macro tools, is not blocked. Volume and media keys are the exception.
- Some mice handle their extra buttons in their own software, and CatSit cannot block a button that Windows never reports as one.

Changes in each version are in [docs/release-notes](docs/release-notes).

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows.

```bash
git clone https://github.com/glvckoma/CatSit.git
cd CatSit
dotnet build CatSit.sln -c Release
dotnet test tests/CatSit.Core.Tests/CatSit.Core.Tests.csproj -c Release
```

Publish a self-contained single-file exe:

```bash
dotnet publish src/CatSit/CatSit.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

To build the installer, see [installer/README.md](installer/README.md).

| Folder | Contents |
|---|---|
| `src/CatSit.Core` | Detection, learning, sprites and sound synthesis, with no UI |
| `src/CatSit` | The WPF app, input hooks, overlay and tray |
| `tests/CatSit.Core.Tests` | xUnit tests |
| `installer` | Inno Setup installer |
| `packaging/winget` | Draft winget manifest |

The cat and the app icon are drawn as pixel grids in C#, and the built-in sounds are synthesized while the app runs.

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

MIT, see [LICENSE](LICENSE).

Made by [glvckoma](https://github.com/glvckoma).
