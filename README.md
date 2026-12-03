# Coffee Break

A small Windows system tray app that keeps your PC awake - with a clear choice between keeping only the **computer** awake and keeping the **display** on too.

## Download

Grab the latest version from [Releases](https://github.com/CaptainLost/coffee-break/releases/latest):

- `CoffeeBreak-<version>-win-x64.exe` - single file, runs on any 64-bit Windows 10/11.
- `CoffeeBreak-<version>-win-x64-requires-dotnet.exe` - tiny file, needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) installed.

No installer: put the exe anywhere and run it. Windows SmartScreen may warn on first launch because the file is not code-signed - choose *More info* > *Run anyway*.

## Modes

| Tray icon | Mode | What it does |
|---|---|---|
| Grey, empty cup | **Off** | Normal Windows power behavior. |
| Brown cup | **Keep computer awake** | The PC won't go to sleep, but the display may still turn off. |
| Orange cup with steam | **Keep computer and display awake** | The PC won't sleep and the display stays on. |

## Usage

- **Right-click** the cup icon to pick a mode, a duration, or autostart.
- **Double-click** toggles between *Off* and the last mode you used.
- **Duration** - *Unlimited*, or 15 min / 30 min / 1 h / 2 h / 4 h / 8 h. When time is up the app switches itself off and shows a notification. Remaining time is shown in the menu and in the icon tooltip.
- **Start with Windows** - adds the app to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin rights needed).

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

To get a single, self-contained executable:

```
dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
```

The self-contained file is ~50 MB because it bundles the .NET runtime. Use `--self-contained false` instead for a small executable that requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) on the target machine.

## Releasing

Pushing a version tag builds, tests and publishes both executables to GitHub Releases:

```
git tag v1.0.0
git push origin v1.0.0
```

## Project layout

```
CoffeeBreak.slnx
.github/workflows/       release pipeline
src/                     tray application (WinForms)
tests/CoffeeBreak.Tests/ xUnit tests for settings, countdown and session restore
```
