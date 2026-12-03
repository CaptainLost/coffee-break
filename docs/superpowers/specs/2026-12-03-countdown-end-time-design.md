# Countdown end time in the tray menu and tooltip

## Intent

The user wants to see when keep-awake will stop. Today the remaining time is only in the tooltip and as a static "Remaining" menu item frozen at the moment the menu opened.

## Goals

- Menu and tooltip show the end time: `Ends at 17:35`, or `Ends tomorrow at 01:35` when it falls on the next calendar day.
- "Remaining" in an open menu ticks every second.
- Both lines appear only while a countdown runs.

## Non-goals

- Icon changes (draining coffee was offered and not chosen).
- Custom durations or picking an end time.

## Approaches

| Approach | Trade-off |
|---|---|
| **Exact time in menu and tooltip (chosen)** | Precise, needs a hover or click. |
| Coffee level drains in the icon | Visible at a glance, only approximate. |
| Both | Most information, more work. |

## Design

- 24-hour `HH:mm`, seconds dropped.
- End time comes from the stored `CountdownEndsAtUtc` (set on every activation), converted to local time, so it does not jitter between ticks.
- Tooltip: `Coffee Break: <status>\nRemaining: h:mm:ss\nEnds at HH:mm`.
- Menu: `Ends at HH:mm` is a disabled item right after `Remaining`.
- Live tick: on each countdown tick, if the menu is open and its structure is unchanged, top-level item texts are updated with `SetMenuItemInfo` and the open menu window is invalidated so it repaints.

## Risk

Repainting an open native menu is not guaranteed by documentation. If it does not repaint, "Remaining" stays static while open; the end time still answers the question.
