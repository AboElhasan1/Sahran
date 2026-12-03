# Sahran · سهران

A tiny one-button app that keeps your PC awake so downloads, renders and long
tasks are never interrupted by sleep or the screen turning off.

English | العربية

![Sahran in English](docs/screenshot-en.png)
![سهران بالعربية](docs/screenshot-ar.png)

**Developer:** [AboElhasan1](https://github.com/AboElhasan1)

## What it does

- **Starts active.** The moment you open Sahran it is already keeping the PC
  awake, so there is nothing to remember.
- **One big button.** Click it to stop; click again to start. Green glow means
  the PC will stay awake.
- **Lives in the tray.** When you press ✕ you choose what happens:
  - **Keep in tray** — the window hides and the app keeps working in the
    background (the "quick access" area near the clock).
  - **Quit** — closes completely and restores normal sleep behaviour.
- **English and Arabic.** Use the `AR` / `EN` pill in the top-left corner. The
  choice is saved and used next time. Arabic uses the bundled Tajawal font, so
  it looks the same on every PC.
- **Drag anywhere** on the window to move it.

## System tray

- Click (or double-click) the tray icon to bring the window back.
- Right-click the icon for **Show Window**, **Turn On / Turn Off**, and
  **Exit**.
- If the icon is hidden, click the small arrow in the tray area. You can pin it
  from *Settings → Personalization → Taskbar → Other system tray icons*.

## Notes

- Sahran never changes a Windows power setting permanently. While active it
  uses `SetThreadExecutionState` to ask Windows to stay awake, and it releases
  that request when you turn it off or quit.
- Closing the **laptop lid** is a separate Windows setting. To stop lid-close
  sleep: *Control Panel → Power Options → Choose what closing the lid does →
  Do nothing*.
- Fully offline. No install, no tracking.

## Files

| File | Purpose |
| --- | --- |
| `Sahran.exe` (parent folder) | Ready-to-run build (no .NET needed) |
| `Sahran/Program.cs` | Entry point + hidden screenshot mode for testing |
| `Sahran/MainForm.cs` | Window, sleep prevention, tray icon, language switching |
| `Sahran/Controls.cs` | Power button, close button, language pill, dialog buttons |
| `Sahran/ClosePrompt.cs` | The "keep in tray or quit" dialog |
| `Sahran/AppFonts.cs` | Loads the bundled Tajawal Arabic font |
| `Sahran/AppSettings.cs` | Remembers the chosen language (`%APPDATA%\Sahran`) |
| `Sahran/Theme.cs` | Colors |
| `Sahran/Fonts/` | Tajawal Regular + Bold (SIL Open Font License) |
| `Sahran/make-icon.ps1` | Generates the app icon |
| `Sahran/build.ps1` | Rebuilds and produces the single-file exe |

## Rebuild (optional)

Needs the .NET 8 SDK. From inside the `Sahran` folder:

```powershell
.\build.ps1
```

Output: a single standalone `Sahran.exe` in the parent folder (and in
`Sahran/dist/`), with no .NET runtime required on the target machine.

## License

Code: MIT. Bundled Tajawal font: SIL Open Font License — see
`Sahran/Fonts/OFL.txt`.
