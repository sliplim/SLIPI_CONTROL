# SLIPI CONTROL Rust migration status

This source snapshot contains SLIPI CONTROL and the Norbanner companion shell. This is not a verified installer.

## Connected in source

- Six tabs, icon navigation, shared dark UI and RU/EN strings for the SLIPI shell, Games, Crosshair and Clips.
- Home system snapshot and responsive polling while the page is open.
- Game profiles, automatic process matching, crosshair/FPS/replay/performance flags, JSON import/export and a 100-entry profile change history.
- The 125 legacy crosshair templates and first-launch import of old `crosshair-library.json`/`crosshairs.json`. A layer editor now exposes layer visibility/type, dimensions, transforms, colour/opacity, outline width, line style and custom points; the pixel editor remains available. The SVG renderer covers the legacy layer families and preserves original imported layer JSON.
- Clip capture and instant replay, WASAPI system loopback from Windows' default output, optional DirectShow microphone, quality settings, search/sort/date/size, rename, open in player, open folder and folder selection.
- PresentMon FPS widget settings and existing Norbanner settings UI.

## Still outstanding

- The SVG crosshair renderer is not an exact match for the old WPF geometry pipeline. Display tint, complete blur/outline behavior, layer reorder controls and undo/redo are incomplete. Crosshair export and backup/restore are also not connected.
- Clip thumbnails and duration, trim/compress, disk-space reporting and persistent library metadata are incomplete. FFmpeg must be available on PATH or next to the app.
- Norbanner does not have a full Russian translation yet. Its settings UI still needs RU strings throughout and a full visual pass to match SLIPI.
- Old-data migration is partial. Game profiles and user crosshairs import on first use; old clip settings are read. There is no general backup/restore migration flow.
- FPS needs PresentMon.exe; GPU readings currently depend on nvidia-smi.exe.

## Verification

Build verification was not run, as requested. Rust, Node.js, pnpm and .NET are not installed in this environment, so compile and runtime behavior are not confirmed. GitHub Actions on Windows must produce a green run before its artifact is treated as an executable build.