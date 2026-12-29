# SLIPI migration audit (checkpoint)

## Source inventory

| Area | SLIPI source / dependency | State in Rust target |
|---|---|---|
| Main/dashboard and telemetry | `Dashboard.cs`, `Redesign.cs`, `MainViewModel.cs`; `LibreHardwareMonitorLib`, WMI (`System.Management`) | Reuses Norbanner's Windows system sampler in Rust for CPU, RAM, system disk and uptime. The dashboard is live and samples only while the Home component is mounted. GPU sensors, graphs for non-CPU values, and module controls remain to migrate. |
| Games | `Games.cs`, `Features.cs`, `MainViewModel.cs`; Win32 process/window tracking and JSON profiles | Source retained under `legacy/SLIPI_CONTROL`. Detection, per-game actions, profile import/export and rollback are not wired into the Rust UI yet. |
| Crosshair | `CrosshairStudio.cs`, `Crosshairs/`; Win32 overlay/input APIs | Source retained. Existing overlay and presets are not yet wired to Rust; custom pixel editor is not implemented in this checkpoint. |
| Clips | `Recording.cs`, `Clips.cs`, `ClipsPage.cs`; `ScreenRecorderLib 7.0.1`, Win32 capture and file watchers | Source retained. Recording, playback, thumbnails and library management are not connected to the Rust UI yet. |
| Personalization | SLIPI `Desktop.cs`, `ViewModel.Extras.cs`; Norbanner `apps/settings`, `crates/norbanner-config`, `crates/norbanner-shell`, `crates/norbanner-theme`, and the `apps/shell` Win32/D3D process | Norbanner's full settings UI and Rust settings backend are embedded in the Personalization tab. The system shell remains a companion executable because it owns Win32 desktop windows and its own message loop. |
| Application settings | SLIPI `Studio.cs` and `More.cs` | Rust UI currently persists monitor interval; the primary navigation is icon-only in the WebView profile. Broader app settings, diagnostics, backup/import and migration are not implemented yet. |

## Data compatibility

The old SLIPI application data directory is `%LOCALAPPDATA%\\SLIPI CONTROL`; its game profiles are stored as JSON there. The Rust target does not migrate that data yet. Keep the legacy tree and existing user data intact until per-module migration code is added and exercised.

## Build and verification

Static source checks only were available in this environment. No Rust, Node/pnpm or .NET toolchain is installed here, so neither the Tauri app nor the legacy modules could be compiled or launched. `MIGRATION_STATUS.md` documents the current build prerequisites and command sequence.

