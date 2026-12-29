# SLIPI CONTROL Rust migration status

This source tree is a development checkpoint, not a feature-complete replacement yet.

## Connected in this checkpoint

- Six top-level tabs in one Tauri/React window, with icon-only navigation.
- Russian and English strings for the SLIPI shell, dashboard, Games, Crosshair, Clips and app Settings views.
- Live CPU, RAM, system disk and uptime on Home, sampled only while Home is open.
- Games: Rust commands list and persist profiles, detect running process names with Windows `tasklist`, and import the old `game-profiles.json` on first read.
- Crosshair: Rust commands persist designs, with a pixel grid editor and live visual preview in the app.
- Clips: Rust commands record the desktop to MP4 with FFmpeg, list/open/delete files, and expose FPS and bitrate choices. Existing `record-folder.txt` and `ffmpeg.exe` locations are reused.
- Personalization: Norbanner's settings app/configuration is embedded; its desktop shell stays a companion process because it owns Win32 desktop windows and a separate message loop.

## Still not at full parity

- The original crosshair presets, layer model, import/export, and click-through always-on-top system overlay are not yet ported. The current editor saves new simple and pixel designs only.
- Game profile flags are stored, but automatic profile actions (crosshair overlay, FPS widget, instant replay, and power plan changes) are not yet wired to Rust.
- Clip recording currently uses FFmpeg desktop capture without audio. Instant replay buffer, trimming/compression, thumbnails, rename, and the original ScreenRecorderLib audio controls are not yet ported. FFmpeg must be installed on PATH or placed beside the app.
- Norbanner upstream source has no Russian locale. Its embedded settings remain English/other upstream locales; RU/EN is not complete across the entire app.
- Old user crosshair library and other settings do not have a full migration path yet. Existing files are left untouched.
- The full visual redesign of Norbanner personalization has not been completed.

## Verification

JSON manifests are checked statically. This environment has no Rust, Node.js, pnpm or .NET toolchain, so the frontend and Rust code have not been compiled or run here. The included GitHub Actions workflow is the next available build check after pushing the source.
