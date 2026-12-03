# Countdown End Time Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Show when keep-awake ends, in the tray menu and tooltip, with "Remaining" ticking live in an open menu.

**Architecture:** A pure `CountdownStatus` record carries remaining time, local end time and local now, and formats the end line. `TrayMenu` and `TrayTooltip` take it instead of a bare `TimeSpan?`. `PopupMenu` keeps the open menu so `TrayApp` can push refreshed texts on each tick.

**Tech Stack:** .NET 10, CsWin32, xUnit (existing).

**Spec:** `docs/superpowers/specs/2026-12-03-countdown-end-time-design.md`

## Global Constraints

- Same as `docs/superpowers/plans/2026-12-03-win32-tray.md`: no comments, English strings, no em dashes, repo test naming, conventional commits, no Claude attribution, zero AOT warnings.
- Copy: `Ends at HH:mm`, `Ends tomorrow at HH:mm` (24-hour, invariant culture).

## Review Focus

1. **Countdown ends while the menu is open.** Expected: no crash; the open menu may stay stale until closed; choosing an item still works. Live refresh skips when the item count changed.
2. **Open submenu (Duration) during a tick.** Expected: the root menu still updates, the submenu is untouched.
3. **Midnight crossing.** Covered by tests (`tomorrow`).

---

### Task 1: End time in the model

**Files:**
- Create: `src/CountdownStatus.cs`
- Modify: `src/TrayMenuState.cs`, `src/TrayMenu.cs`, `src/TrayTooltip.cs`, `src/TrayApp.cs`
- Test: `tests/CoffeeBreak.Tests/CountdownStatusTests.cs`, `tests/CoffeeBreak.Tests/TrayMenuTests.cs`, `tests/CoffeeBreak.Tests/TrayTooltipTests.cs`

**Interfaces:**
- Produces: `internal sealed record CountdownStatus(TimeSpan Remaining, DateTime EndsAtLocal, DateTime NowLocal)` with `string RemainingText` (`Remaining: h:mm:ss`) and `string EndsAtText`.
- `TrayMenuState(KeepAwakeMode Mode, int DurationMinutes, CountdownStatus? Countdown, bool AutostartEnabled)`.
- `TrayTooltip.Text(KeepAwakeMode mode, CountdownStatus? countdown)`.

- [ ] **Step 1: Failing tests**
  - `CountdownStatusTests`: `Same_day_end_shows_the_time` (now 2026-12-03 16:53, ends 17:35:40 -> `Ends at 17:35`), `Next_day_end_says_tomorrow` (now 23:10, ends 2026-12-04 01:35 -> `Ends tomorrow at 01:35`), `Remaining_text_uses_hours_minutes_seconds` (0:42:17).
  - `TrayMenuTests`: existing countdown test switches to `CountdownStatus`; new `End_time_follows_remaining_during_a_countdown` (disabled, no action, text `Ends at 17:35`); `Remaining_time_is_hidden_without_a_countdown` also asserts no `Ends` item.
  - `TrayTooltipTests`: `Appends_remaining_time_during_a_countdown` expects a third line `Ends at 17:35`.
- [ ] **Step 2: Run, expect build failure.** `dotnet test CoffeeBreak.slnx -c Release`
- [ ] **Step 3: Implement**; `TrayApp` builds `CountdownStatus` from `_countdown.Remaining`, `_settings.CountdownEndsAtUtc.ToLocalTime()` and `DateTime.Now`.
- [ ] **Step 4: Run, expect all green.**
- [ ] **Step 5: Commit** `feat: show when the countdown ends`

### Task 2: Live refresh of the open menu

**Files:**
- Modify: `src/PopupMenu.cs` (static -> `internal sealed class PopupMenu`), `src/TrayApp.cs`, `src/NativeMethods.txt`

**Interfaces:**
- `TrayAction? Show(HWND owner, IReadOnlyList<MenuEntry> entries, int x, int y)` (instance); `void RefreshTexts(IReadOnlyList<MenuEntry> entries)` - no-op unless a menu is open and its top-level item count equals `entries.Count`; sets `MIIM_STRING` of each top-level `MenuCommand`/`MenuSubmenu`, then invalidates every `#32768` window whose `MN_GETHMENU` is the open menu.
- `TrayApp.OnCountdownTick` calls `RefreshTexts(TrayMenu.Build(CurrentMenuState()))` after refreshing the tray icon.

- [ ] **Step 1: Implement and build** (`dotnet build CoffeeBreak.slnx -c Release`, 0 warnings).
- [ ] **Step 2: Full suite green, AOT publish without warnings.**
- [ ] **Step 3: Manual check with the user:** with a 15 minute countdown, open the menu and watch "Remaining" tick for a few seconds.
- [ ] **Step 4: Commit** `feat: tick the remaining time in the open menu`
