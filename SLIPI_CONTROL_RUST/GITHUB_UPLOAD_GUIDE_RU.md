# SLIPI CONTROL — загрузка Rust-исходника на GitHub

## Сначала проверь назначение архива

ZIP содержит исходный проект и workflow для GitHub Actions. Это development checkpoint: в нём уже есть Rust-команды для профилей игр, сохранения новых прицелов и записи MP4 через FFmpeg. Полный перенос исходных прицельных пресетов/оверлея, действий игровых профилей, аудио и монтажа клипов, а также русской локализации Norbanner ещё не завершён. Сборка локально не проверена.

## Загрузка через GitHub Desktop

1. Скачай ZIP и выбери **Извлечь всё**.
2. В GitHub Desktop открой нужный репозиторий `SLIPI_CONTROL` и нажми **Show in Explorer**.
3. Из распакованного архива скопируй в корень локального репозитория папку `SLIPI_CONTROL_RUST` и папку `.github`.
4. Если Windows спросит, объедини `.github\workflows`. Замени старую папку `SLIPI_CONTROL_RUST` новой. Не копируй ZIP как один файл и не трогай скрытую папку `.git`.
5. Вернись в GitHub Desktop, проверь **Changes** и введи описание, например `Update Rust migration source`.
6. Нажми **Commit to rust-migration**. Если этой ветки нет, создай её через **Branch → New branch**.
7. Нажми **Push origin** или **Publish branch**.
8. На GitHub открой **Actions → SLIPI CONTROL Rust**. Если запуск завершится зелёным статусом, открой его и скачай ZIP из **Artifacts**.

Не удаляй старую установленную версию, пока не проверишь собранный artifact на своём компьютере.

## Build prerequisites for local compilation

- Windows 10/11
- Rust toolchain from `rust-toolchain.toml`
- Node.js 22 and pnpm 10
- Microsoft WebView2 Runtime
- FFmpeg on PATH or `ffmpeg.exe` next to SLIPI CONTROL for screen recording

Commands from the repository root:

```powershell
Set-Location SLIPI_CONTROL_RUST/apps/slipi
pnpm install --frozen-lockfile
pnpm build
Set-Location ../..
cargo build --release -p norbanner -p slipi-control
```
