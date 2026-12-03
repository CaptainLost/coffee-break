# Coffee Break

A small Windows system tray app that keeps your PC awake - with a clear choice between keeping only the **computer** awake and keeping the **display** on too.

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
dotnet publish src -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The self-contained file is ~110 MB because it bundles the .NET runtime. Use `--self-contained false` instead for a small executable that requires the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) on the target machine.

## Project layout

```
CoffeeBreak.slnx
src/                     tray application (WinForms)
tests/CoffeeBreak.Tests/ xUnit tests for settings, countdown and session restore
```
