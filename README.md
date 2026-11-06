# Never Sleep

A tiny one-button app that keeps your PC awake so downloads and long tasks won't be interrupted by sleep or screen-off.

**Developer:** [AboElhasan1](https://github.com/AboElhasan1) — GitHub: AboElhasan1

## Usage

Double-click `NeverSleep.exe` (no install, no extra files).

- **Grey button:** Off — your PC behaves normally.
- **Click the button:** Turns green with a soft glow, status changes to **"On — Your laptop won't sleep"**.
- **Click again:** Back to normal.

Drag the window from any empty area.

## System tray

- The ✕ button **doesn't quit the app** — it hides the window to the system tray (bottom-right, near the clock) so it keeps preventing sleep.
- To bring it back: **click (or double-click) the tray icon**.
- Right-click the tray icon for:
  - **Show Window**
  - **Turn On / Turn Off** (toggle sleep prevention without opening the window)
  - **Exit** (quits completely and restores normal power behavior)

> If the icon is hidden, click the small arrow in the tray area. You can pin it from Settings → Personalization → Taskbar → Other system tray icons.

## Notes

- The app **doesn't permanently change any Windows setting** — it just asks Windows to stay awake while it's running (same idea as Caffeine / Insomnia).
- Closing the **laptop lid** may still sleep because that's a separate system setting. To prevent it:
  `Control Panel → Power Options → Choose what closing the lid does → Do nothing` (battery & plugged in).
- Quitting the app restores normal power behavior automatically.
- Fully offline, no tracking.

## Files

| File | Purpose |
| --- | --- |
| `NeverSleep.exe` (in parent folder) | Ready-to-run build |
| `NeverSleep/Program.cs` | Entry point + hidden screenshot mode for testing |
| `NeverSleep/MainForm.cs` | Window, button, sleep prevention (`SetThreadExecutionState`) + tray icon |
| `NeverSleep/Controls.cs` | Round button and close button drawing |
| `NeverSleep/make-icon.ps1` | Generates the app icon |
| `NeverSleep/build.ps1` | Rebuilds and produces a single-file exe |

## Rebuild (optional)

Needs .NET 8 SDK, then from inside the `NeverSleep` folder:

```powershell
.\build.ps1
```

Output: `dist\NeverSleep.exe` (single standalone file, no .NET needed on the target machine).
