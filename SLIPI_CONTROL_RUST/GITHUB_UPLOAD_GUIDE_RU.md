# SLIPI CONTROL — загрузка исходников и получение сборки

## Что находится в архиве

Архив содержит исходный проект `SLIPI_CONTROL_RUST` и workflow `.github/workflows/build-rust.yml`. Это не готовый установщик и не exe. Новые файлы в репозитории появятся только после коммита и отправки именно этой версии в нужную ветку.

## Через GitHub Desktop

1. Распакуй `SLIPI_CONTROL_Rust_checkpoint.zip`.
2. В GitHub Desktop выбери репозиторий `SLIPI_CONTROL` и нажми **Show in Explorer**.
3. Скопируй папку `SLIPI_CONTROL_RUST` из архива в корень репозитория и подтверди замену старой папки.
4. Скопируй `.github/workflows/build-rust.yml` в одноимённый путь внутри репозитория. Сохрани остальные файлы в `.github`.
5. В GitHub Desktop проверь список **Changes**, создай commit, затем нажми **Push origin**. На ветке `rust-migration` нажми **Publish branch**, если GitHub Desktop предлагает публикацию.
6. Открой GitHub → **Actions** → **SLIPI CONTROL Rust**. Дождись завершения workflow.
7. Чтобы скачать приложение, открой успешный запуск workflow и скачай artifact `SLIPI_CONTROL_RUST`. Кнопка **Code → Download ZIP** скачивает исходники выбранной ветки, а не собранную программу.

## Как проверить, что GitHub показывает новые файлы

После Push открой на GitHub именно ветку `rust-migration` и проверь дату последнего коммита/файлы `SLIPI_CONTROL_RUST/apps/slipi/src-tauri/src/features.rs` и `SLIPI_CONTROL_RUST/apps/slipi/src/crosshair-render.tsx`. Если смотреть `main`, изменения появятся там только после слияния ветки. Убедись, что workflow запущен после нового коммита, а не скачивай artifact от прежнего запуска.

Этот исходный snapshot пока не проверен сборкой. Если workflow завершится ошибкой, artifact с готовым приложением не появится; журнал ошибки будет в упавшем запуске Actions.

## Для локальной сборки

Нужны Windows 10/11, Rust toolchain, Node.js 22, pnpm 10 и WebView2 Runtime. FFmpeg нужен для записи клипов.

```powershell
Set-Location SLIPI_CONTROL_RUST/apps/slipi
pnpm install --frozen-lockfile
pnpm build
Set-Location ../..
cargo build --release -p norbanner -p slipi-control
```