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
        [RelayCommand]
        private async Task DownloadOffice()
        {
            LoadingStatus = true;
            const string fileName = "Configuration.xml";
            System.Text.StringBuilder fileContent = new("""
<Configuration ID="aa6c9195-b180-4d82-b808-48f4d1886c73">
  <Add OfficeClientEdition="64" Channel="PerpetualVL2024">
    <Product ID="ProPlus2024Volume" PIDKEY="XJ2XN-FW8RK-P4HMP-DKDBV-GCVGB">
      <Language ID="ru-ru" />
""" + "\n");
            var selectionWindow = new Views.OfficeSelectionWindow();
            bool? result = selectionWindow.ShowDialog();
            if (!selectionWindow.IsConfirmed)
            {
                TabItemDescription = "Установка офиса отменена";
                LoadingStatus = false;
                return;
            }
            if (!selectionWindow.officeSelections[0]) { fileContent.Append("""      <ExcludeApp ID="Access" />""" + "\n"); }
            if (!selectionWindow.officeSelections[1]) { fileContent.Append("""      <ExcludeApp ID="OneDrive" />""" + "\n"); }
            if (!selectionWindow.officeSelections[2]) { fileContent.Append("""      <ExcludeApp ID="Outlook" />""" + "\n"); }
            if (!selectionWindow.officeSelections[3]) { fileContent.Append("""      <ExcludeApp ID="Publisher" />""" + "\n"); }
            if (!selectionWindow.officeSelections[4]) { fileContent.Append("""      <ExcludeApp ID="Excel" />""" + "\n"); }
            if (!selectionWindow.officeSelections[5]) { fileContent.Append("""      <ExcludeApp ID="Lync" />""" + "\n"); }
            if (!selectionWindow.officeSelections[6]) { fileContent.Append("""      <ExcludeApp ID="OneNote" />""" + "\n"); }
            if (!selectionWindow.officeSelections[7]) { fileContent.Append("""      <ExcludeApp ID="PowerPoint" />""" + "\n"); }
            if (!selectionWindow.officeSelections[8]) { fileContent.Append("""      <ExcludeApp ID="Word" />""" + "\n"); }
            fileContent.Append("""
    </Product>
  </Add>
  <Property Name="SharedComputerLicensing" Value="0" />
  <Property Name="FORCEAPPSHUTDOWN" Value="FALSE" />
  <Property Name="DeviceBasedLicensing" Value="0" />
  <Property Name="SCLCacheOverride" Value="0" />
  <Property Name="AUTOACTIVATE" Value="1" />
  <Updates Enabled="TRUE" />
  <RemoveMSI />
</Configuration>
""");
            const string officePath = @"C:\Program Files\Microsoft Office\";
            if (!Directory.Exists(officePath)) { Directory.CreateDirectory(officePath); }
            File.WriteAllText(officePath + fileName, fileContent.ToString());

            const string urlOffice = "https://officecdn.microsoft.com/pr/wsus/setup.exe";
            using var httpClient = new System.Net.Http.HttpClient();
            var response = await httpClient.GetAsync(urlOffice, System.Net.Http.HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            await using (var contentStream = await response.Content.ReadAsStreamAsync())
            await using (var fileStream = new FileStream(@"C:\Program Files\Microsoft Office\setup.exe", FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
            {
                await contentStream.CopyToAsync(fileStream);
            }

            const string reg = """reg add "HKCU\Software\Microsoft\Office\16.0\Common\ExperimentConfigs\Ecs" /v "CountryCode" /t REG_SZ /d "std::wstring|US" /f""";
            await WinCmdService.RunInCMD(reg);
            const string command = """cd /d "C:\Program Files\Microsoft Office" && setup.exe /configure Configuration.xml""";
            LoadingStatus = false;
            await WinCmdService.RunInCMD(command);
        }
    }
}
