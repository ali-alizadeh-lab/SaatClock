# SaatClock 2.0.1
<!-- SaatClock download card: upload the SVG to docs/preview/download-button.svg first. -->
<p align="center">
  <a href="https://github.com/ali-alizadeh-lab/SaatClock/releases/download/v2.0.1/SaatClock-v2.0.1-Windows.zip">
    <img src="docs/preview/download-button.svg" alt="Download SaatClock 2.0.1 for Windows" width="760">
  </a>
</p>

<p align="center">
  <a href="https://github.com/ali-alizadeh-lab/SaatClock/releases/tag/v2.0.1">View release notes and checksums</a>
  ·
  <a href="README_FA.md">راهنمای فارسی</a>
</p>

A customizable flip-clock screensaver for Windows, featuring a mechanical-style flip animation, a glass-inspired settings interface, custom backgrounds, and Persian/Gregorian date support.

![SaatClock screensaver preview](docs/preview/screensaver-amber-theme2.png)

<p>
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/License-MIT-blue.svg"></a>
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6">
  <img alt=".NET Framework 4.8" src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4">
  <img alt="Version 2.0.1" src="https://img.shields.io/badge/Version-2.0.1-success">
</p>

**[فارسی](README_FA.md)**

---

## Overview

SaatClock is a Windows screensaver built around a customizable flip-clock display. It combines an animated mechanical-style clock with a dark, glass-inspired settings window. You can customize the clock, choose a background, adjust the animation, and select which displays should show the screensaver.

The project is written in **C# using Windows Forms** and targets **.NET Framework 4.8**. It does not require third-party runtime libraries.

## Features

### Mechanical-style flip animation

- Perspective-style flipping leaves with easing and a soft landing.
- Dynamic shading and shadows that change during the flip.
- Each digit animates independently.
- Animation can be disabled or adjusted for different performance preferences.

![Flip animation frames](docs/preview/screensaver-amber-theme3.png)

### Customizable clock

- 12-hour or 24-hour time display.
- Optional seconds and date.
- Persian or Gregorian calendar.
- Adjustable clock size, digit spacing, and screen position.

### Glass-inspired settings interface

- Custom dark interface with rounded corners and animated interactions.
- Windows Acrylic, frosted-glass, and solid appearance options.
- Live clock preview.
- English and Persian interface, including right-to-left Persian layout.
- Keyboard navigation.

### Custom backgrounds

Choose an image, a solid colour, or the default black background.

Supported image formats: **JPG, JPEG, PNG, BMP, GIF, and TIFF**.

Available display modes:

- Fill
- Fit
- Stretch
- Center
- Tile

You can also adjust image brightness and add a dark overlay with configurable opacity. The application stores the image file path rather than embedding a copy of the image. If the file is unavailable or cannot be decoded, SaatClock falls back to a plain background and reports the issue in the settings window.

### Appearance and display options

- Eight built-in themes plus custom colours.
- Adjustable digit and card colours.
- Adjustable card corner radius.
- All displays, primary display, or a selected display.
- Options for handling other displays.
- Cursor visibility and exit sensitivity.
- Overall software brightness control.

### Performance

- Avoids continuous full-screen repainting while the clock is idle.
- Pre-rendered card artwork and targeted repainting.
- Frame pacing during animation.
- Automatic quality reduction on slower systems.

### DPI and multi-monitor support

SaatClock is designed to work with per-monitor DPI scaling and multi-monitor configurations, including mixed display scaling.

## Screenshots

The screenshots below are included in the repository:

- `docs/preview/screensaver-amber-theme.png` — screensaver preview.
- `docs/preview/flip-animation-frames.png` — flip animation sequence.
- `docs/preview/settings-pages-fa.png` — settings interface preview.

## Requirements

- Windows 10 or Windows 11.
- .NET Framework 4.8.
- To build from source: Visual Studio with the **.NET desktop development** workload and the **.NET Framework 4.8 Developer Pack / Targeting Pack**.

## Installation

A prebuilt binary release is not currently provided. You can build the screensaver from source:

1. Build the project using the instructions in [Build from source](#build-from-source).
2. Locate `SaatClock.scr` in the Release output folder. The Release build is configured to copy the application executable to the `.scr` extension. Verify that the file exists after building; `Build-SCR.bat` is also provided to create it from `SaatClock.exe`.
3. Copy `SaatClock.scr` to a permanent folder.
4. Right-click the file and choose **Install**, or open Windows **Screen Saver Settings** and select SaatClock.
5. Use **Settings** to configure the clock and **Preview** to test it.

Keep the `.scr` file in a permanent location. Do not move or delete it after selecting it as your screensaver.

## Build from source

1. Clone or download this repository.
2. Open `SaatClock.sln` in Visual Studio.
3. Ensure the **.NET desktop development** workload and the **.NET Framework 4.8 targeting pack** are installed.
4. Select **Release** and **Any CPU**.
5. Build the solution (`Ctrl+Shift+B`).
6. Check the output directory, normally `bin\Release`, for:
   - `SaatClock.exe`
   - `SaatClock.scr`

You can also build from a Developer Command Prompt:

```bat
msbuild SaatClock.sln /p:Configuration=Release
```

If you need to create the `.scr` file manually after building, run `Build-SCR.bat` from the repository folder.

## Command-line options

The screensaver supports the standard Windows screensaver command-line switches:

| Command | Description |
|---|---|
| `SaatClock.exe /s` | Run the screensaver. |
| `SaatClock.exe /c` | Open the settings window. |
| `SaatClock.exe /c:HWND` | Open settings with the specified owner window handle. |
| `SaatClock.exe /p HWND` | Show the preview inside the Windows Screen Saver Settings dialog. |
| `SaatClock.exe /p:HWND` | Preview using the colon-form handle. |
| `SaatClock.exe` | Open settings. |

## Settings reference

| Section | Options |
|---|---|
| **Clock** | 12/24-hour format, seconds, date, Persian/Gregorian calendar, size, digit spacing, and 3×3 screen-position grid. |
| **Appearance** | Built-in themes, custom digit and card colours, and card corner radius. |
| **Background** | Image or solid colour, image display mode, brightness, dark overlay, and opacity. |
| **Animation** | Enable/disable flipping, animation speed, and smoothness/performance mode. |
| **Display** | All displays, primary display, or selected display; handling of other displays; cursor and exit behaviour. |
| **About** | Version, active window effect, developer details, GitHub and email links, interface language, and restore-defaults option. |

Settings are stored under:

```text
HKEY_CURRENT_USER\Software\SaatClock
```

Preferences from earlier AquaClock versions are also read from:

```text
HKEY_CURRENT_USER\Software\AquaClock
```

When settings are saved, they are written to the SaatClock registry key.

## Glass effect troubleshooting

The settings window selects an available appearance effect automatically:

1. Windows Acrylic.
2. Frosted glass using a blurred desktop snapshot.
3. Solid appearance.

If you need to select an effect manually, create or edit the following DWORD value:

```text
HKEY_CURRENT_USER\Software\SaatClock\GlassPreference
```

| Value | Effect |
|---:|---|
| `0` or missing | Automatic selection |
| `1` | Windows Acrylic |
| `2` | Frosted glass |
| `3` | Solid |

The About page shows which effect is currently active.

## Known limitations

- WebP and HEIC images are not supported without an additional imaging component or library.
- Animated GIF files display their first frame only.
- Overall brightness is software image dimming; it does not control the physical monitor backlight.
- The clock uses Bahnschrift SemiBold Condensed when available, with Segoe UI Semibold or Arial as fallbacks.

## Testing status

The maintenance changes listed for version 2.0.1 have been reviewed statically. Version 2.0.1 has **not yet been independently built and run on Windows as part of this review**. Earlier development notes refer to Mono-based rendering and stress tests, but those tests have not been independently repeated for this maintenance version.

Before distributing a binary, please verify the following on a Windows machine:

1. Build the solution in Visual Studio using **Release | Any CPU** and confirm that both `SaatClock.exe` and `SaatClock.scr` are produced.
2. Test the Acrylic and frosted-glass fallback effects.
3. Test `/p` preview inside Windows Screen Saver Settings.
4. Test multi-monitor setups, including displays with different DPI scaling.
5. Check animation smoothness and frame pacing on the target hardware.
6. Confirm that background images load correctly and that missing or unsupported files are handled gracefully.

Please report reproducible bugs through [GitHub Issues](https://github.com/ali-alizadeh-lab/SaatClock/issues).

## Source structure

```text
Program.cs                    Application entry point and command-line parsing
Native/                       Windows API declarations and wrappers
Rendering/                    Clock rendering, layout, animation, timing, and images
ScreenSaver/                  Screensaver windows, monitor handling, and preview host
Settings/                     Settings model, persistence, and theme presets
Ui/                           Settings interface, widgets, glass effects, and localization
docs/preview/                 Project preview images
```

## Developer

**Ali Alizadeh**

- GitHub: [@ali-alizadeh-lab](https://github.com/ali-alizadeh-lab)
- Email: [alializaaddeh@gmail.com](mailto:alializaaddeh@gmail.com)

## Contributing

Bug reports, suggestions, and improvements are welcome. Before opening an issue, please check whether it has already been reported. For code changes, consider opening a pull request with a clear description of the change and how it was tested.

## License

SaatClock is released under the **MIT License**. You may use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the software, provided that the copyright and permission notice are included with substantial portions of the software.

See [LICENSE](LICENSE) for the full license text.

Copyright (c) 2026 Ali Alizadeh.
