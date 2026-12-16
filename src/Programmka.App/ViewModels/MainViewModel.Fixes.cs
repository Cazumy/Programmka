#pragma warning disable IDE0079 // Удалить ненужное подавление
#pragma warning disable CS8618
#pragma warning disable CA1416 // Проверка совместимости платформы

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Programmka.Middleware;
using Programmka.Models;
using Programmka.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace Programmka.ViewModels
{
    public partial class MainViewModel
    {
        [ObservableProperty] private string textInfoFix;

        [ObservableProperty] private BitmapImage currentInfoImage;
        [RelayCommand] public void DeleteTextInfoFix()
        {
            TextInfoFix = "Описание проблемы.";
            CurrentInfoImage = ImagesService.LoadImage("pack://application:,,,/Programmka;component/Resources/Images/InfoExamples/info-image-example.png");
        }
        ////
        [RelayCommand] public void ShowInfoFixHardDisks()
        {
            TextInfoFix = "Внутренние диски SATA (жесткие диски и твердотельные накопители) могут отображаться как съемные носители.\n" +
                "Перед фиксом прежде всего проверьте наличие доступных обновлений BIOS.\n" +
                "При исправлении все диски, подключенные через SATA порт будут отображаться как внутренние диски.";
            CurrentInfoImage = ImagesService.LoadImage("pack://application:,,,/Programmka;component/Resources/Images/InfoExamples/disk-duplication.png");
        }
        [RelayCommand] public void FixHardDisks() => CommandMiddleware.Run(async () =>
        {
            const string command = "reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\storahci\\Parameters\\Device\" /f /v TreatAsInternalPort /t REG_MULTI_SZ /d \"0\\0 1\\0 2\\0 3\\0 4\\0 5\\0 6\\0 7\\0 8\\0 9\\0 10\\0 11\\0 12\\0 13\\0 14\\0 15\\0 16";
            await WinCmdService.RunInCMD(command);
            TabItemDescription = "Исправление применено, перезагрузите ПК";
        }).Execute(null);
        ////
        [RelayCommand] private void ShowInfoFixArrowLabels()
        {
            TextInfoFix = "Исправление временно отключено. Старый способ мог нарушить отображение значков.";
            CurrentInfoImage = ImagesService.LoadImage("pack://application:,,,/Programmka;component/Resources/Images/InfoExamples/arrow-labels-tweak-bug.png");
        }
        ////
        [RelayCommand] private void ShowInfoRestoreSysFiles()
        {
            TextInfoFix = "Произойдёт проверка и автоматическое восстановление повреждённых системных файлов Windows, используя их кэшированные копии и файлы из Центра обновления.";
            CurrentInfoImage = ImagesService.LoadImage("pack://application:,,,/Programmka;component/Resources/Images/InfoExamples/restore-sys-files.png");
        }
        [RelayCommand]
        private async Task RestoreSysFiles()
        {
            if (LoadingStatus) return;

            LoadingStatus = true;
            try
            {
                TabItemDescription = await _maintenance.RestoreSystemFilesAsync(status => TabItemDescription = status);
            }
            catch (Exception error)
            {
                Trace.TraceError("Восстановление системных файлов: {0}", error);
                TabItemDescription = "Не удалось завершить восстановление. Подробности в журнале.";
            }
            finally
            {
                LoadingStatus = false;
            }
        }
        ////
        [RelayCommand] private void ShowInfoAppVerifier()
        {
            TextInfoFix = "Устранение проблем с компонентами Windows, вызванных неправильными путями к .dll-файлам, которые загромождают диск C:\\. Исправление автоматически обновит соответствующие записи реестра, чтобы они указывали на правильные расположения файлов, и перемещает файлы в соответствующий каталог C:\\Windows\\SysWOW64.";
            CurrentInfoImage = ImagesService.LoadImage("pack://application:,,,/Programmka;component/Resources/Images/InfoExamples/app-verifier.png");
        }
        [RelayCommand] private async Task ReplaceAppVerifierDll()
        {
            const string bat = """
@echo off
setlocal

REM Define constants
set "COMP=HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData\S-1-5-18\Components"
set "OUT_DIR=C:\Windows\SysWOW64"

REM Start processing
goto :Process

:Fix
REM Arguments: %1 - Registry key suffix, %2 - Old file path, %3 - New file path
set "KEY=%COMP%\%~1"
set "OLD_FILE=%~2"
set "NEW_FILE=%~3"

REM Search for the registry value matching the old file path
for /f "tokens=1,2,*" %%A in ('reg query "%KEY%" 2^>nul') do (
    if "%%B"=="REG_SZ" if /i "%%C"=="%OLD_FILE%" (
        set "VAL=%%A"
        goto :Found
    )
)

REM If not found, log and check the file existence
echo Value %OLD_FILE% not found in %KEY%
goto :CheckFile

:Found
REM Update the registry value to the new file path
reg add "%KEY%" /v "%VAL%" /t REG_SZ /d "%NEW_FILE%" /f >nul && (
    echo Registry component %KEY%\%VAL% fixed
) || (
    echo Failed to update registry for %KEY%\%VAL%
)

:CheckFile
REM Check if the old file exists and move it to the new location
if exist "%OLD_FILE%" (
    move /Y "%OLD_FILE%" "%NEW_FILE%" >nul && (
        echo %OLD_FILE% successfully moved to %NEW_FILE%
    ) || (
        echo Failed to move %OLD_FILE%
    )
) else (
    echo %OLD_FILE% does not exist, nothing to move
)
goto :EOF

:Process
REM Fix registry and move files
call :Fix "0AF818DE4685190F5347FAF54BD80C82" "C:\appverifUI.dll" "%OUT_DIR%\appverifUI.dll"
call :Fix "E0C37F311948CF28AE087B694A681271" "C:\vfcompat.dll" "%OUT_DIR%\vfcompat.dll"

REM End script
endlocal
""";
            await WinCmdService.RunBat(bat, false);
            TabItemDescription = "Исправление применено";
        }
    }
}
