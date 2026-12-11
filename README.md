# CrabScrub

[العربية](README.ar.md)

A tiny, offline Windows utility that temporarily locks your **keyboard, mouse and touch screen** so you can wipe them clean without accidental input. A pixel crab keeps you company.

| English | العربية |
|---|---|
| ![English](docs/en-main.png) | ![Arabic](docs/ar-main.png) |

## Features
- Locks the keyboard, mouse and/or touch screen (choose which in Settings).
- **Cleaning timer**: 30 s, 1, 2, 3, 5, 10 minutes or a custom length (10 s - 60 min), with a live countdown and progress bar.
- **Automatic unlock** when the timer ends, plus a completion notification and sound.
- **Safe by design**: hold **Esc for 3 seconds** at any time to unlock; the Cancel button works when the mouse isn't locked.
- Arabic (RTL) and English (LTR) interface; switch instantly in Settings, the choice is remembered.
- Follows the Windows dark/light app mode. No internet, no dependencies, one small exe.

## Supported languages
Arabic (default) and English. Strings live in `src/Lang.ar.cs` and `src/Lang.en.cs`; adding a language means adding one file and listing it in `src/Loc.cs`.

## Installation
Download `CrabScrub.exe` from [Releases](https://github.com/al9i8/CrabScrub/releases), or build it yourself (no admin needed, uses the C# compiler built into Windows / .NET Framework 4.x):

```
build.cmd
powershell -ExecutionPolicy Bypass -File install.ps1
```

`install.ps1` installs per-user (Start Menu, Desktop, Settings > Apps). Uninstall with `uninstall.ps1`. Windows SmartScreen may warn because the exe is unsigned.

## Usage
1. Open CrabScrub. Click the gear (or the settings card) to pick the language, duration and devices.
2. Click **Start cleaning** (or press Enter). Input is locked and the countdown starts.
3. Clean. When the timer reaches zero everything unlocks automatically.

Settings are stored in `%APPDATA%\CrabScrub\settings.ini`.

## Emergency unlock
- **Hold Esc for 3 seconds.** This works even if you locked the keyboard.
- **Ctrl+Alt+Del** and **Win+L** can never be blocked by CrabScrub.
- Closing or killing the process (Task Manager, or a crash) releases the lock: Windows removes the hooks with it.
- Locking also ends if the PC is locked, signs out or sleeps.

## Screenshots
![Countdown](docs/en-cleaning.png) ![Settings](docs/en-settings.png)

## Development
```
CrabScrub.exe --selftest   # logic checks, no real input
CrabScrub.exe --e2e        # injects real input to verify blocking, timeout and Esc hold (~7 s, briefly blocks input)
```
A failing check writes its reason to `%TEMP%\crabscrub-selftest.txt`.

Known limit: apps that read raw touch (WM_POINTER) input directly can bypass the touch lock.

## Contributing
Issues and pull requests are welcome at <https://github.com/al9i8/CrabScrub>. Please keep it small and dependency-free, and run both self-tests before sending a PR.

## License
MIT. The crab sprite is a pixel take on Ferris (CC0).
