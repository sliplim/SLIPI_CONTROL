# SLIPI CONTROL 0.1

## Сборка (Windows 10/11 x64)
1. Установите .NET 10 SDK.
2. Запустите build.bat. Программа появится в publish\SLIPI_CONTROL.exe.
3. Установщик: откройте installer.iss в Inno Setup и нажмите Ctrl+F9. Результат: Output\SLIPI_CONTROL_Setup.exe.

Журнал ошибок: %LOCALAPPDATA%\SLIPI CONTROL\log.txt

## Ограничения
Права администратора не запрашиваются, поэтому автозагрузка «для всех пользователей» только показывается.
Очищаются лишь файлы старше суток в %LOCALAPPDATA%\Temp.
