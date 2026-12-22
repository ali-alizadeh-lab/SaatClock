# SaatClock 2.0.1 – flip-clock screensaver for Windows

C# / Windows Forms, **.NET Framework 4.8**, Windows 10 and 11, no external dependencies.

![SaatClock screensaver preview](docs/preview/screensaver-amber-theme.png)

## Maintenance update 2.0.1

This maintenance release hardens UI-thread image loading, balances high-resolution timer requests,
adds the promised frosted-glass fallback when Windows acrylic cannot be enabled, makes DIB/GDI
resource cleanup exception-safe, and makes Release builds fail when `SaatClock.scr` cannot be produced.
The Maximum animation mode is documented accurately as clamped to 60–144 fps.

## What is new

| Area | Result |
|---|---|
| **Flip animation** | Real mechanical leaf: perspective projection (the leaf grows as it swings toward you), gravity-style acceleration, soft landing with a tiny rebound, dynamic shading of the leaf and shadows that change with the angle on both halves, thickness highlight on the leaf edge, hinge pin notches. Every digit animates independently. See `docs/preview/flip-animation-frames.png`. |
| **Settings window** | Completely custom dark glass UI (no default WinForms controls): acrylic / frosted glass, rounded corners, hover and slide animations, live preview with the real flip animation, keyboard navigation, English and Persian (RTL) interface. |
| **Backgrounds** | Image (JPG, JPEG, PNG, BMP, GIF, TIFF), solid colour, or default black. Fill / Fit / Stretch / Center / Tile, brightness, dark overlay with opacity, EXIF rotation applied. Only the file *path* is stored. A missing or broken file falls back to a plain background and tells you why. |
| **Settings** | Clock, Appearance, Background, Animation, Display and About pages (list below). Saved with **Apply** / **OK**; **Cancel** discards. |
| **Performance** | Idle clock = zero repaints. Pre-rendered card artwork, dirty-rectangle painting, high-resolution frame pacing, no per-frame object creation, automatic quality reduction on slow machines. |
| **DPI / multi-monitor** | Per-monitor DPI awareness (sharp on 125 %–200 % displays), one window per monitor, optional "primary only / selected monitor" with black cover for the others. |

## Build

1. Open `SaatClock.sln` in **Visual Studio 2019 / 2022** (needs the *.NET desktop development* workload and the .NET Framework 4.8 targeting pack).
2. Select **Release | Any CPU** and build (`Ctrl+Shift+B`).
3. A Release build produces `bin\Release\SaatClock.exe` **and** `bin\Release\SaatClock.scr` (the same program, copied by a post-build step).
   `Build-SCR.bat` does the same copy by hand if you ever need it.

Command line alternative: `msbuild SaatClock.sln /p:Configuration=Release`

## Install

1. Copy `SaatClock.scr` to a permanent folder.
2. Right-click it and choose **Install** (or open *Settings → Personalization → Lock screen → Screen saver settings* and pick SaatClock).
3. **Settings…** in that dialog opens the new settings window; **Preview** shows the clock live.

To test without installing: `SaatClock.exe /s` (run), `SaatClock.exe /c` (settings).

### Command line (unchanged)

| Switch | Action |
|---|---|
| `/s` | run the screensaver (single instance per session) |
| `/c` or `/c:HWND` | settings dialog (modal over the given window when a handle is passed) |
| `/p HWND` or `/p:HWND` | preview inside the Screen Saver Settings dialog |
| *(none)* | settings |

## Settings reference

* **Clock** – 12/24-hour, seconds, date, Persian/Gregorian calendar, size (40–160 %), digit spacing (0–200 %), position (3×3 grid).
* **Appearance** – 8 themes + custom, digit colour, card colour, card corner radius.
* **Background** – type, image file, display mode, image brightness, dark overlay on/off + opacity, solid colour, *Restore default black background*.
* **Animation** – flip on/off, speed (50–250 %), smoothness: *Efficient* (30 fps), *Balanced* (60 fps), *Maximum* (display refresh rate clamped to 60–144 fps, highest rendering quality).
* **Display** – all monitors / primary only / selected monitor, what other monitors do (black / untouched), hide cursor, wake sensitivity, overall brightness.
* **About** – version, active window effect, developer details, clickable GitHub profile and email, interface language (Auto / English / فارسی), and restore all defaults.

Settings are stored in `HKEY_CURRENT_USER\Software\SaatClock`. Existing preferences from `HKEY_CURRENT_USER\Software\AquaClock` are still read; the next save writes them under the new SaatClock key.

### Troubleshooting the glass effect

The settings window picks the best effect automatically: **Windows acrylic** (Windows 10 1803+ with transparency enabled) → **frosted glass** (own blurred desktop snapshot) → **solid**. If it looks wrong on your machine create the DWORD
`HKEY_CURRENT_USER\Software\SaatClock\GlassPreference` = `1` acrylic, `2` frosted, `3` solid (`0` / missing = automatic). The *About* page shows which one is active.

## Developer

**Ali Alizadeh**  
GitHub: [ali-alizadeh-lab](https://github.com/ali-alizadeh-lab)  
Email: [alializaaddeh@gmail.com](mailto:alializaaddeh@gmail.com)

## License

SaatClock is open-source software released under the **MIT License**. You may use,
copy, modify, and redistribute it, including for commercial purposes, provided
you retain the copyright and license notice. The software is provided without
warranty. See [LICENSE](LICENSE) for the full license text.

Copyright (c) 2026 Ali Alizadeh.

## Source layout

```
Program.cs                    entry point, /s /c /p parsing
Settings/                     ClockSettings (model), SettingsStore (registry + migration), ThemePresets
Rendering/                    ClockRenderer (scene, flip drawing), ClockLayout, CardSprites (pre-rendered art),
                              BackgroundLayer + ImageLoader, FlipMotion (easing), FrameScheduler + ClockEngine (timing),
                              ClockDisplayControl (WinForms host), DateFormatter, FontResolver, Gfx
ScreenSaver/                  ScreenSaverContext (monitors), ScreenSaverForm (per monitor), PreviewHostForm
Ui/                           GlassWindow (alpha surface, DWM), GlassBackdrop (acrylic/frosted/solid), DibSurface,
                              UiScene + Widgets + UiCanvas (window-less controls), SettingsScene (pages), SettingsForm, Loc
Native/NativeMethods.cs       all P/Invoke in one place (every wrapper fails soft)
```

`ClockRenderer` knows nothing about windows; the screensaver, the preview pane and the live preview in the settings all use the same renderer.

## Review of version 1 – what was wrong and what changed

* The 16 ms WinForms `Timer` only fires on the ~15.6 ms system tick, so it ran at about 32 fps, and it **repainted the full screen forever**, even when nothing moved. → frame pacing thread with 1 ms timer resolution that runs only during a flip; idle wake-up once per second; dirty-rectangle invalidation.
* Fonts, brushes, paths and strings were created for every digit on every frame. → everything is pre-rendered or cached; frame painting allocates nothing but text layout.
* The "flip" was a vertical clip squeeze of text. → real perspective leaf (sliced projection) with shading and shadows.
* No DPI manifest: blurry output on scaled displays and wrong monitor bounds. → `app.manifest` with per-monitor v2 awareness; windows are pinned to physical monitor bounds.
* An invalid `/p` handle opened the settings dialog. → exits silently.
* `/c:HWND` owner was ignored. → dialog is modal over the passed window.
* The paint code read `DateTime.Now` in the paint handler; background and clock state could disagree within a frame. → time is sampled once per update step.
* A theme silently changed the background colour. → theme and background are independent now (migrated for existing users).
* Multi-monitor: no cover for unused monitors, no selection. → Display settings.
* Settings form was Persian-only, fixed size, not DPI aware. → bilingual, DPI scaled, fits the working area.

## Verification status

The 2.0.1 maintenance changes were reviewed statically in this pass. This environment does not
provide Windows or MSBuild, so this exact revision has **not** been compiled or run here. The
original development notes record earlier Mono-based rendering and stress tests; those results
have not been independently repeated for 2.0.1.

Before publishing a release, please verify on Windows:

1. Build **Release | Any CPU** in Visual Studio and confirm that both `SaatClock.exe` and
   `SaatClock.scr` are produced.
2. Acrylic and the frosted fallback, including the case where DWM acrylic is unavailable.
3. Preview pane (`/p`) inside *Screen Saver Settings*.
4. Multi-monitor and mixed-DPI setups.
5. Frame pacing on the target hardware, especially with *Maximum* quality.

## Limitations

* Image formats are those GDI+ can decode: JPG, PNG, BMP, GIF (first frame only), TIFF. **WebP and HEIC are not supported** without adding Windows Imaging Component or a library.
* "Overall brightness" is software dimming of the picture (as in version 1), not display backlight control.
* The digit font is *Bahnschrift SemiBold Condensed* when installed (Windows 10 1709+), otherwise *Segoe UI Semibold* / *Arial*.
* The flip artwork is an original design inspired by mechanical flip clocks; it is not a copy of any commercial product.
* The Persian calendar uses .NET's `PersianCalendar` (33-year arithmetic rule), which matches the official calendar for current years.
