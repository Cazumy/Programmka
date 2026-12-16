<img width="1100" height="680" alt="image_2025-08-28_23-11-00" src="https://github.com/user-attachments/assets/3fa01b6b-b6d9-46eb-adb1-fce354db585c" />
<img width="1100" height="680" alt="image_2025-08-28_23-11-10" src="https://github.com/user-attachments/assets/b5e350b2-062a-4722-8b08-7fa221a9e168" />

## Автоматическая сборка

GitHub Actions собирает проект и запускает тесты при push в `main`, в pull request к `main` и при ручном запуске. После успешной проверки скачайте автономный `Programmka.exe` для Windows x64 из раздела **Artifacts** на странице запуска **Actions → Build Programmka**.

Локальная проверка выполняется командой `dotnet run --project tests/Programmka.Tests -c Release` на Windows x64.

## Выпуск новой версии

1. Обновите `Version` в `Directory.Build.props`.
2. Выполните `dotnet publish src/Programmka.App -c Release`.
3. Загрузите опубликованный `Programmka.exe` в GitHub Release с тегом `v<версия>`.
4. Выполните `./scripts/New-ReleaseManifest.ps1 -Executable <путь-к-Programmka.exe>` и опубликуйте полученный `version.json` в ветке `main`.

При наличии SHA-256 приложение предлагает сохранить проверенный файл. Закройте приложение перед заменой установленного EXE. Для выпусков без контрольной суммы приложение открывает страницу релиза.
