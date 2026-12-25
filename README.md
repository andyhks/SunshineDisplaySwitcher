# Sunshine Display Switcher

A lightweight native Windows tray application that automatically switches Windows to your second screen (`Win+P -> Second screen only`) when a Sunshine remote session connects, and restores your previous display setup when Sunshine disconnects.

## Features

- **Automatic Sunshine Detection**: Tails `C:\Program Files\Sunshine\config\sunshine.log` in real time (`CLIENT CONNECTED` / `CLIENT DISCONNECTED`) without needing to edit Sunshine app commands or run as Administrator.
- **Pre-Stream Snapshot & Auto-Restore**: Captures your Windows display topology and active path/mode configuration before switching, then restores it automatically when the remote session ends (or if Sunshine restarts/rotates its log).
- **Configurable Modes**:
  - On Connect: *Second screen only (`Win+P -> External`)*, *Extend displays*, or *Specific display only*.
  - On Disconnect: *Restore previous display setup*, *PC screen only*, or *Extend displays*.
- **Main Screen Audio Output**: Automatically switches Windows default audio playback to your configured main audio device (auto-detected on first run, e.g. your main monitor speakers or desktop speakers) on computer/app startup, when waking from sleep/hibernate, and when returning to the main screen (with retry handling while DisplayPort/HDMI audio wakes up, plus optional volume % setting).
- **Responsive Font Scaling & Multi-Language UI**: Automatically scales UI fonts and wraps layout controls cleanly when resizing the window, and supports **English**, **粵語 (Cantonese)**, and **繁體中文 (Traditional Chinese)**.
- **System Tray & Windows Startup**: Minimizes to the system tray with live status icon (Blue = monitoring, Green = streaming active, Gray = paused), tray quick actions, and optional *Start with Windows*.

## Files

- `dist\SunshineDisplaySwitcher-Setup.exe` — Single-file Windows Setup installer & uninstaller (installs to `%LocalAppData%\Programs\SunshineDisplaySwitcher`, creates Start Menu & Desktop shortcuts, registers in Windows Installed Apps, and supports optional auto-start).
- `bin\SunshineDisplaySwitcher.exe` — Compiled standalone Windows x64 executable (`.NET Framework 4.x`, no extra runtime install required).
- `build.ps1` — Rebuilds `bin\SunshineDisplaySwitcher.exe` using the built-in Windows `csc.exe`.
- `build_installer.ps1` — Builds `dist\SunshineDisplaySwitcher-Setup.exe`.
- `MainForm.cs`, `DisplayManager.cs`, `AudioManager.cs`, `SunshineMonitor.cs`, `AppSettings.cs`, `IconHelper.cs`, `Program.cs`, `app.manifest`, `Installer\*`.

## Usage

1. Run `bin\SunshineDisplaySwitcher.exe`.
2. Ensure your second monitor (or TV / virtual / dummy display) is connected so Windows sees 2 displays.
3. Keep **Enable Auto-Switch** checked (default) and close or hide the window to leave it monitoring in the system tray.
4. Optionally enable **Start automatically with Windows** inside the app.
