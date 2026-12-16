using Microsoft.Win32;
using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace Programmka.Services
{
    public static class DesktopTweaks
    {
        public static void SetLabelArrows(bool value)
        {
            if (value)
            {
                const string subkey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons";
                const string key = "29";
                using var target = Registry.LocalMachine.CreateSubKey(subkey);
                target.SetValue(key, "", RegistryValueKind.String);
            }
            else
            {
                const string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\"; const string dir = "Shell Icons";
                RegeditService.DeleteSubkey(subKey, dir);
            }
        }
        public static bool CheckLabels()
        {
            const string subKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons", key = "29";
            return RegeditService.ContainsReg(RegistryHive.LocalMachine, subKey, key);
        }
        /// <summary>
        /// Create two images in params folder, but first delete all files in this folder with folder itself (if its already exist with\without files)
        /// </summary>
        /// <param name="wallpaperFolder">name of temp folder for images</param>
        /// <returns>images path (string, string) or (null, null) if there is no wallpaper image in current Windows10</returns>
        public static (string?, string?) LoadWallpaperImage(string wallpaperFolder)
        {
            string? wallpaperPath;

            string appFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), wallpaperFolder);
            if (Directory.Exists(appFolder))
            {
                foreach (var file in Directory.GetFiles(appFolder))
                {
                    File.Delete(file);
                }
                Directory.Delete(appFolder);
            }
            Directory.CreateDirectory(appFolder);
            wallpaperPath = Path.Combine(appFolder, "default_background.jpg");
            var existingPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Themes\\TranscodedWallpaper");
            if (File.Exists(existingPath))
            {
                File.Copy(existingPath, wallpaperPath);
            }
            else { return (null, null); }

            string compressedWallpaper = Path.Combine(appFolder, "compressed_wallpaper.jpg");
            using var inputStream = File.OpenRead(wallpaperPath!);
            var frame = BitmapFrame.Create(inputStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var encoder = new JpegBitmapEncoder { QualityLevel = 35 };
            encoder.Frames.Add(frame);
            using var outputStream = new FileStream(compressedWallpaper, FileMode.Create);
            encoder.Save(outputStream);

            return (wallpaperPath, compressedWallpaper);
        }
        public static void SetWallpaperCompression(bool value)
        {
            int keyValue = value ? 100 : 80;
            RegeditService.SetWallpaperCompressionQuality(keyValue);
        }
        public static bool CheckWallpaperCompression()
        {
            const string subKey = @"Control Panel\Desktop"; const string key = "JPEGImportQuality"; const int value = 100;
            return RegeditService.ContainsRegValue(RegistryHive.CurrentUser, subKey, key, value);
        }
        public static void SetHighlightColor(string rgbValue)
        {
            const string subkey = @"Control Panel\Colors";
            RegeditService.CreateReg(RegistryHive.CurrentUser, subkey, "Hilight", value: rgbValue);
            RegeditService.CreateReg(RegistryHive.CurrentUser, subkey, "HotTrackingColor", value: rgbValue);
        }
        public static string GetHighlightColor()
        {
            const string subkey = @"Control Panel\Colors";
            return RegeditService.GetRegValue<string>(RegistryHive.CurrentUser, subkey, "Hilight")!;
        }
    }
}
