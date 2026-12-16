using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Programmka.Middleware;
using Programmka.Models;
using Programmka.Services;

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;


using static Programmka.Services.SystemTweaks;

using static Programmka.Services.ExplorerTweaks;

using static Programmka.Services.DesktopTweaks;

namespace Programmka.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly AppUpdaterService _updater;
        private AppUpdaterService.UpdateInfo? _availableUpdate;
        internal MainViewModel(AppUpdaterService updater)
        {
            _updater = updater;
            CommandMiddleware.SetStatus = status => TabItemDescription = status;
            SetWallpaperImage();
            SetHighlightBrush();
            DeleteTextInfoFix();

            WallpaperCompression = new( // init here cause of conflict beetween static and this
                onStatus: "Выкл.",
                offStatus: "Вкл.",
                initial: CheckWallpaperCompression(),
                callback: value =>
                {
                    SetWallpaperCompression(value); // static method
                    this.UpdateWallpaperImage(); // instance method
                });
            UpdateWallpaperImage();

            TabItemDescription = String.Empty;
        }
        [RelayCommand] private async Task MainWindowLoaded()
        {
            UpdateCleanupPageInfo();

            try
            {
                _availableUpdate = await _updater.CheckForUpdateAsync();
                UpdateAvailable = _availableUpdate is not null;
            }
            catch (Exception error)
            {
                Trace.TraceWarning("Проверка обновлений: {0}", error);
            }
        }
        [RelayCommand] private static void MainWindowClosing()          // deleting all (as planned) temp files on exit
        {
            if (Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), wallpaperFolder)))
            {
                try
                {
                    Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), wallpaperFolder), true);
                }
                catch (Exception e) { Trace.TraceError("{0}", e); }
            }
        }
        [ObservableProperty] private bool updateAvailable;
        [RelayCommand]
        private async Task UpdateApp()
        {
            if (_availableUpdate is not { } update || LoadingStatus)
                return;

            try
            {
                if (update.Sha256 is null)
                {
                    Process.Start(new ProcessStartInfo(update.ReleasePage.AbsoluteUri) { UseShellExecute = true });
                    return;
                }

                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Сохранить проверенное обновление",
                    FileName = "Programmka.exe",
                    DefaultExt = ".exe",
                    Filter = "Приложение (*.exe)|*.exe"
                };
                if (dialog.ShowDialog() != true)
                    return;

                LoadingStatus = true;
                TabItemDescription = "Загрузка обновления...";
                await _updater.DownloadVerifiedAsync(update, dialog.FileName);
                TabItemDescription = "Обновление проверено и сохранено. Закройте приложение перед заменой файла.";
            }
            catch (Exception error)
            {
                Trace.TraceError("Загрузка обновления: {0}", error);
                TabItemDescription = "Не удалось загрузить или проверить обновление.";
            }
            finally
            {
                LoadingStatus = false;
            }
        }

        public string ProgrammVersion => $"Programmka {AppUpdaterService.DisplayVersion}";

        #region tweaks
        #region base
        public ToggleAction Hibernation { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckHibernation(),
            callback: SetHibernationAsync);
        public ToggleAction MouseAcceleration { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckMouseAcceleration(),
            callback: SetMouseAcceleration);
        public ToggleAction KeySticking { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckKeySticking(),
            callback: SetKeySticking);
        #endregion
        #region explorer
        [RelayCommand] private static void ReloadExplorer()
        {
            foreach (var process in Process.GetProcessesByName("explorer"))
            {
                process.Kill();
            }
            Process.Start("explorer.exe");
        }
        public ToggleAction DiskDuplicate { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckDuplicate(),
            callback: SetDiskDuplicate);
        public ToggleAction QuickAccess { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckQuickAccess(),
            callback: SetQuickAccess);
        public ToggleAction Objects3D { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: Check3DObjects(),
            callback: SetObjects3D);
        public ToggleAction NetworkIcon { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckNetworkIcon(),
            callback: SetNetworkIcon);
        public ToggleAction FileExtensions { get; } = new(
            onStatus: "Вкл.",
            offStatus: "Выкл.",
            initial: CheckFileExtensions(),
            callback: SetFileExtensions);
        #endregion
        #region activations
        [RelayCommand]
        private async Task ActivateWindows()
        {
            LoadingStatus = true;
            await WinCmdService.RunInPowerShell("irm https://get.activated.win | iex", showWindow: false);
            LoadingStatus = false;
        }

        [RelayCommand] private void ActivateWinRar()
        {
            LoadingStatus = true;
            var dialog = HandyControl.Controls.MessageBox.Show("Вы меняли директорию по умолчанию для установки WINRAR?", "Ответьте на вопрос", MessageBoxButton.YesNoCancel);
            string? selectedFolderPath;
            if (dialog == MessageBoxResult.Cancel) { LoadingStatus = false; TabItemDescription = "Процесс активации прерван"; return; }
            else if (dialog == MessageBoxResult.No)
            {
                selectedFolderPath = @"C:\Program Files\WinRAR";
            }
            else
            {
                var folderDialog = new Microsoft.Win32.OpenFolderDialog { Title = "Выберите папку, в которой установлен WinRar" };
                folderDialog.ShowDialog();
                selectedFolderPath = folderDialog.FolderName;
            }
            if (string.IsNullOrEmpty(selectedFolderPath)) { LoadingStatus = false; TabItemDescription = "Процесс активации прерван"; return; }
            const string key = @"RAR registration data
PROMSTROI GROUP
15 PC usage license
UID = 42079a849eb3990521f3
641221225021f37c3fecc934136f31d889c3ca46ffcfd8441d3d58
9157709ba0f6ded3a528605030bb9d68eae7df5fedcd1c12e96626
705f33dd41af323a0652075c3cb429f7fc3974f55d1b60e9293e82
ed467e6e4f126e19cccccf98c3b9f98c4660341d700d11a5c1aa52
be9caf70ca9cee8199c54758f64acc9c27d3968d5e69ecb901b91d
538d079f9f1fd1a81d656627d962bf547c38ebbda774df21605c33
eccb9c18530ee0d147058f8b282a9ccfc31322fafcbb4251940582";
            File.WriteAllText(selectedFolderPath + @"\rarreg.key.txt", key);
            TabItemDescription = "WinRar успешно активан";
            LoadingStatus = false;
        }
        #endregion
        #endregion
    }
}
