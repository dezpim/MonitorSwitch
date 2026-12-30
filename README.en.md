# MonitorSwitch

[한국어](README.md) | **English**

A lightweight Windows GUI + System Tray utility for 3-monitor setups to switch cleanly between **Normal Mode (Displays 1 & 2 only)** and **Movie Mode (Display 3 only)** with a single click.

Windows' built-in `Win + P` shortcut only supports 2-display switching (`PC screen only` / `Second screen only`), making it tedious to toggle between a 2-monitor desktop setup and a dedicated 3rd display (TV / projector). `MonitorSwitch` solves this with zero dependencies.

---

## Features

- **Live 3-Monitor Visual Diagram**
  - Displays the current `ON` / `OFF` state of Displays 1, 2, and 3 in real time (auto-refreshes every 1.5s).
- **One-Click Mode Switching**
  - **Normal Mode (`1 + 2 ON, 3 OFF`)**: Keeps Displays 1 & 2 at their exact resolutions and coordinates while detaching Display 3.
  - **Movie Mode (`3 Only + Move Chrome`)**: Detaches Displays 1 & 2, sets Display 3 as primary `(0, 0)`, and automatically restores/maximizes your active Chrome window (prioritizing video/streaming tabs like YouTube, Netflix, etc.) onto Display 3.
  - **All Displays (`1 + 2 + 3 ON`)**: Re-enables all three monitors in their full layout whenever needed.
- **Windows CCD API + Hardware EDID Identification (`QueryDisplayConfig` / `SetDisplayConfig`)**
  - Because Windows dynamically renumbers `\\.\DISPLAY1~3` when monitors are detached, `MonitorSwitch` identifies each physical display by its immutable EDID hardware ID (`GSM778B`, `SAM0E25`, `ITE9320`) and switches atomically via `SetDisplayConfig`.
- **System Tray Support**
  - Closing the window or clicking `Hide to Tray` keeps the app running quietly in the system tray.
  - Double-click the tray icon to reopen the window, or right-click to switch modes directly or exit.
- **Bilingual UI (Korean / English — System Default)**
  - Automatically follows your Windows UI language (`ko` → Korean, otherwise English) on first launch.
  - Switch anytime via the **`EN` / `한국어`** button in the top-right corner of the diagram or from the tray context menu. Your choice is saved in `lang.cfg`.
- **Zero External Dependencies**
  - Built solely on Windows' built-in `.NET Framework 4.x` and `user32.dll` (`EnumDisplayDevices`, `ChangeDisplaySettingsEx`).

---

## Default Monitor Layout

| Display | Device Name | Resolution / Refresh | Normal Mode (`1+2`) | Movie Mode (`3 Only`) | All Displays (`1+2+3`) |
| :---: | :--- | :--- | :---: | :---: | :---: |
| **1** | `\\.\DISPLAY1` | `2560 × 1440 @ 59Hz` | **ON** (Primary `0, 0`) | OFF | **ON** (Primary `0, 0`) |
| **2** | `\\.\DISPLAY2` | `3440 × 1440 @ 60Hz` | **ON** (Extended `0, 1440`) | OFF | **ON** (Extended `0, 1440`) |
| **3** | `\\.\DISPLAY3` | `1920 × 1080 @ 60Hz` | OFF | **ON** (Primary `0, 0`) | **ON** (Extended `-1920, 1440`) |

---

## Usage

1. Run `MonitorSwitch.exe`.
2. Click **Normal Mode**, **Movie Mode**, or **All Displays**.
3. Click **`EN` / `한국어`** (or tray menu `Language`) to switch languages at any time.
4. Close the window (`X`) or click **Hide to Tray** to keep it in the system tray.
   - Reopen: double-click the tray icon.
   - Exit completely: right-click the tray icon → **Exit**.
5. *(Optional)* Auto-start with Windows: press `Win + R` → `shell:startup` → place a shortcut to `MonitorSwitch.exe` there.

---

## Customizing & Building

To adapt `MonitorSwitch` to your own monitor resolutions/coordinates, edit `Mon1`, `Mon2`, and `Mon3` in `MonitorSwitch.cs` and run `build.bat` (no Visual Studio or external SDK required on Windows 10/11):

```bat
build.bat
```

---

## Files

- `MonitorSwitch.cs` — Full C# source code (GUI, Tray, L10n, Display Controller)
- `MonitorSwitch.exe` — Ready-to-run 64-bit Windows executable
- `build.bat` — One-click build script using Windows' built-in `csc.exe`
