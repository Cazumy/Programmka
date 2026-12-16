using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Programmka.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace Programmka.ViewModels;

public partial class MainViewModel
{
    private readonly SystemMaintenance _maintenance = new(WindowsMaintenance.RunAsync);

    [ObservableProperty] private string cleanupInfoText = string.Empty;
    [ObservableProperty] private double usedSpaceCDrive;

    [RelayCommand]
    private void UpdateCleanupPageInfo()
    {
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            if (drive.IsReady && drive.TotalSize > 0)
                UsedSpaceCDrive = (1 - drive.TotalFreeSpace / (double)drive.TotalSize) * 100;
        }
        catch (Exception error)
        {
            Trace.TraceWarning("Не удалось получить сведения о системном диске: {0}", error);
        }
    }

    [RelayCommand]
    private Task CheckWinSxS() => RunWinSxSAsync(_maintenance.AnalyzeComponentStoreAsync, "Анализ хранилища компонентов");

    [RelayCommand]
    private Task CleanupWinSxS() => RunWinSxSAsync(_maintenance.CleanupComponentStoreAsync, "Очистка хранилища компонентов");

    private async Task RunWinSxSAsync(Func<Task<(int ExitCode, string Output)>> operation, string title)
    {
        if (LoadingStatus) return;

        LoadingStatus = true;
        CleanupInfoText = $"{title}...";
        try
        {
            var result = await operation();
            var lines = result.Output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => !line.StartsWith('[') || !line.EndsWith(']'));
            CleanupInfoText = result.ExitCode switch
            {
                0 => $"{title}: завершено.",
                3010 => $"{title}: требуется перезагрузка Windows.",
                _ => $"DISM завершился с кодом {result.ExitCode}."
            };
            CleanupInfoText += Environment.NewLine + string.Join(Environment.NewLine, lines.TakeLast(24));
            UpdateCleanupPageInfo();
        }
        catch (Exception error)
        {
            Trace.TraceError("{0}: {1}", title, error);
            CleanupInfoText = "Не удалось запустить или завершить DISM. Подробности в журнале.";
        }
        finally
        {
            LoadingStatus = false;
        }
    }

    [RelayCommand]
    private void CleanupTemp()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:storagesense") { UseShellExecute = true });
            CleanupInfoText = "В параметрах Windows выберите «Временные файлы», затем отметьте категории для очистки.";
        }
        catch (Exception error)
        {
            Trace.TraceError("Открытие параметров хранилища: {0}", error);
            CleanupInfoText = "Не удалось открыть параметры хранилища.";
        }
    }

    [RelayCommand]
    private void EmptyRecycleBin()
    {
        var owner = Application.Current.MainWindow;
        var confirmed = MessageBox.Show(owner, "Удалить содержимое корзины на всех дисках без возможности восстановления?",
                "Очистка корзины", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

        try
        {
            if (!TempCleanService.TryEmptyRecycleBin(new WindowInteropHelper(owner).Handle, confirmed)) return;
            CleanupInfoText = "Корзина очищена.";
            UpdateCleanupPageInfo();
        }
        catch (Exception error)
        {
            Trace.TraceError("Очистка корзины: {0}", error);
            CleanupInfoText = "Не удалось очистить корзину. Подробности в журнале.";
        }
    }
}
