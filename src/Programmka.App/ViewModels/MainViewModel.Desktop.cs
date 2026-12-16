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


using static Programmka.Services.DesktopTweaks;

namespace Programmka.ViewModels
{
    public partial class MainViewModel
    {
        public ToggleAction LabelArrows { get; } = new(
            onStatus: "Выкл.",
            offStatus: "Вкл.",
            initial: CheckLabels(),
            callback: SetLabelArrows);

        [ObservableProperty] private ImageSource wallpaperImageSource;
        private ImageSource? normalImageSource;
        private ImageSource? compressedImageSource;
        private const string wallpaperFolder = "ProgrammkaWallpapersTemp";
        public ToggleAction WallpaperCompression { get; }
        private void SetWallpaperImage()
        {
            var path = LoadWallpaperImage(wallpaperFolder);
#pragma warning disable CS8604 // Возможно, аргумент-ссылка, допускающий значение NULL.
            try
            {
                normalImageSource = ImagesService.LoadImage(path.Item1); //pack
                compressedImageSource = ImagesService.LoadImage(path.Item2); //file
            }
#pragma warning restore CS8604
            catch { Debug.WriteLine("No wallpaper exist"); }
            UpdateWallpaperImage();
        }
        private void UpdateWallpaperImage()
        {
            if (WallpaperCompression == null) { return; }
            if(normalImageSource == null || compressedImageSource == null)
            {
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, 1920, 1080));
                }
                var blackImage = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32);
                blackImage.Render(dv);
                normalImageSource = compressedImageSource = blackImage;
            }
            WallpaperImageSource = WallpaperCompression.IsChecked ? normalImageSource : compressedImageSource;
        }
        [ObservableProperty] private SolidColorBrush selectedBrush;
        partial void OnSelectedBrushChanged(SolidColorBrush value)
        {
            OnPropertyChanged(nameof(BorderBrush));
            OnPropertyChanged(nameof(BackgroundBrush));
        }
        public Brush? BorderBrush => SelectedBrush is SolidColorBrush solid
            ? new SolidColorBrush(solid.Color) : Brushes.Transparent;
        public Brush? BackgroundBrush => SelectedBrush is SolidColorBrush solid
                ? new SolidColorBrush(Color.FromArgb(0x30, solid.Color.R, solid.Color.G, solid.Color.B)) : Brushes.Transparent;
        private void SetHighlightBrush()
        {
            var colorString = GetHighlightColor().Split(' ');
            if (colorString.Length != 3 || !byte.TryParse(colorString[0], out byte r) || !byte.TryParse(colorString[1], out byte g) || !byte.TryParse(colorString[2], out byte b))
            {
                SelectedBrush = Brushes.Transparent;
                return;
            }
            SelectedBrush = new SolidColorBrush(Color.FromRgb(r, g, b));
        }
        [RelayCommand] private static void ChangeHighlightColor(SolidColorBrush brush) => CommandMiddleware.Run(() =>
        {
            if (brush == null) return;
            var color = brush.Color;
            var rgbValue = $"{color.R} {color.G} {color.B}";
            SetHighlightColor(rgbValue);
        }).Execute(null);
    }
}
