# Coffee Break

A small Windows system tray app that keeps your PC awake - with a clear choice between keeping only the **computer** awake and keeping the **display** on too.

## Download

Grab `CoffeeBreak-<version>-win-x64.exe` from the latest [release](https://github.com/CaptainLost/coffee-break/releases/latest). It is a single ~2 MB file that runs on any 64-bit Windows 10/11 without installing .NET. Since 1.1.0 there is only this one file: the separate `-requires-dotnet` build is gone because the app no longer needs .NET at all.

No installer: put the exe anywhere and run it. Windows SmartScreen may warn on first launch because the file is not code-signed - choose *More info* > *Run anyway*.

## Modes

| Tray icon | Mode | What it does |
|---|---|---|
| Grey, empty cup | **Off** | Normal Windows power behavior. |
| Brown cup | **Keep computer awake** | The PC won't go to sleep, but the display may still turn off. |
| Orange cup with steam | **Keep computer and display awake** | The PC won't sleep and the display stays on. |

## Usage

- **Right-click** the cup icon to pick a mode, a duration, or autostart. The menu is a native Windows menu, so it looks like the rest of the system.
- **Keyboard** - press Win+B, move to the cup with the arrow keys, then Enter or Shift+F10 opens the menu.
- **Double-click** toggles between *Off* and the last mode you used.
- **Duration** - *Unlimited*, or 15 min / 30 min / 1 h / 2 h / 4 h / 8 h. While a countdown runs, the menu and the icon tooltip show how long is left and when it ends, for example `Remaining: 0:42:17 (ends at 17:35)`, or `(ends tomorrow at 01:35)` past midnight. The line keeps ticking while the menu is open. When time is up the app switches itself off and shows a notification.
- **Start with Windows** - adds the app to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin rights needed).
- **Exit** - removes the icon and restores normal power behavior right away.

The selected mode and duration are restored on the next start. A running countdown continues where it left off, or ends as *Off* if it expired while the app was closed. Settings live in `%APPDATA%\CoffeeBreak\settings.json`.

> Windows 11 puts new tray icons in the hidden overflow area - drag the cup onto the taskbar to keep it visible.

## How it works

Coffee Break calls [`SetThreadExecutionState`](https://learn.microsoft.com/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate) with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED`, adding `ES_DISPLAY_REQUIRED` in the display mode. It does not simulate input or change your power plan; exiting the app restores normal behavior immediately.

It blocks *idle* timeouts only: manually choosing Sleep, closing the lid, or locking the screen (Win+L) still behave as configured in Windows.

You can confirm it is active from an elevated terminal:

```
powercfg /requests
```

## Build and run

Requirements: Windows 10/11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet build CoffeeBreak.slnx -c Release
dotnet test CoffeeBreak.slnx
dotnet run --project src
```

To get the single native executable (Native AOT):

```
dotnet publish src -c Release -r win-x64 -o publish
```

The result is `publish/CoffeeBreak.exe`, about 2.3 MB, with no .NET runtime needed on the target machine. Publishing needs the Visual Studio "Desktop development with C++" workload. With Visual Studio 2026, also add `C:\Program Files (x86)\Microsoft Visual Studio\Installer` to `PATH` before publishing, because its build tools call `vswhere.exe` without a full path.

## Releasing

Pushing a version tag builds, tests and publishes `CoffeeBreak-<version>-win-x64.exe` to GitHub Releases, with release notes generated from the commits:

```
git tag -a v1.2.0 -m "Coffee Break 1.2.0"
git push origin v1.2.0
```

## Project layout

```
CoffeeBreak.slnx
.github/workflows/       release pipeline
docs/superpowers/        design notes and implementation plans
src/                     tray application (Win32, Native AOT)
tests/CoffeeBreak.Tests/ xUnit tests for settings, countdown, session restore, tray menu and icon
```
