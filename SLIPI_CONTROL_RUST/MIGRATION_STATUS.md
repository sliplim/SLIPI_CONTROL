# SLIPI CONTROL Rust target

This tree is the Rust/Tauri migration target. It is based on the provided Norbanner source (MIT; its LICENSE is retained) so the personalization UI and system backend stay connected to their real configuration and Windows operations.

## Current integration state

- The Tauri application has six SLIPI top-level tabs, an icon-only sidebar, and a dark purple navigation shell. The SLIPI shell supports Russian and English for its current screens.
- Personalization embeds Norbanner's existing settings interface and config/backend. The Norbanner shell binary is built as a companion because its desktop, taskbar, wallpaper and widget windows are a separate Win32 message-loop application. SLIPI does not launch it automatically; the Personalization tab asks before starting it because it may take over the Windows taskbar and desktop.
- The new Rust home page reads CPU, memory, system-disk use and uptime through Norbanner's existing Windows sampler. It polls only while Home is mounted, at the selected interval.
- The original SLIPI C# source is preserved under `legacy/SLIPI_CONTROL` for feature-by-feature migration and data-format reference.
- Games, crosshair and clip capture are not yet wired to Rust UI. Norbanner upstream does not include Russian localization, so its embedded settings currently do not meet the RU/EN translation requirement. They are clearly marked in the UI rather than presented as working controls. Do not treat this tree as a complete replacement build yet.

## Build prerequisites

Rust (the pinned toolchain in `rust-toolchain.toml`), Node.js, pnpm and the Windows WebView2 runtime are required. The current agent environment did not have cargo, rustc, Node.js, pnpm or the .NET SDK, so no compilation or runtime test was possible here.

Build the existing shell and the SLIPI Tauri app from the repository root:

```powershell
cargo build --release -p norbanner
Set-Location apps/slipi
pnpm install --frozen-lockfile
pnpm build
Set-Location ../..
cargo build --release -p slipi-control
```

The `norbanner.exe` and `slipi-control.exe` outputs are currently separate processes. The frontend is one SLIPI CONTROL window; the Norbanner shell is the required desktop engine. The legacy C# modules remain source-only in this migration checkpoint.


