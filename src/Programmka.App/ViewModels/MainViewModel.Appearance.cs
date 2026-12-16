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
        [ObservableProperty] private string? tabItemDescription;
        private bool loadingStatus; // decor for lasting operations
        private static int loadingCounter;
        public bool LoadingStatus
        {
            get => loadingStatus;
            set
            {
                if (value)
                {
                    loadingCounter++;
                    SetProperty(ref loadingStatus, true);
                }
                else
                {
                    if (loadingCounter > 0) loadingCounter--;
                    bool newValue = loadingCounter > 0;
                    SetProperty(ref loadingStatus, newValue);
                }
            }
        }

        [RelayCommand] private void TabMouseEnter(object sender)
        {
            if (sender is TabItem tabItem)
            {
                TabItemDescription = tabItem.Name switch
                {
                    "BaseTweaksItem" => "Базовые твики",
                    "FileExplorerItem" => "Кастомизация проводника",
                    "DesktopItem" => "Кастомизация рабочего стола",
                    "ActivationItem" => "Активация",
                    "FixesItem" => "Исправление багов системы",
                    "Downloads" => "Загрузка приложений и файлов",
                    "Cleanup" => "Очистка системы",
                    _ => string.Empty,
                };
            }
        }
        [RelayCommand] private void TabMouseLeave() => TabItemDescription = string.Empty;
    }
}
