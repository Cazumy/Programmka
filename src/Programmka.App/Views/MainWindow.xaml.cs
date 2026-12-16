using Programmka.ViewModels;
using System.Windows;
using System.Windows.Shell;

namespace Programmka.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        var chrome = new WindowChrome
        {
            CaptionHeight = 0,
            CornerRadius = new CornerRadius(15),
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(6),
            UseAeroCaptionButtons = false
        };
        WindowChrome.SetWindowChrome(this, chrome);
    }
    private void DragWindow(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && e.OriginalSource is DependencyObject element && !IsInsideColorPicker(element))
        {
            this.DragMove();
        }
    }

    private void CloseWindow(object sender, System.Windows.Input.MouseButtonEventArgs e) => this.Close();

    private static bool IsInsideColorPicker(DependencyObject element)
    {
        for (DependencyObject? current = element; current is not null;)
        {
            if (current is HandyControl.Controls.ColorPicker)
                return true;

            current = current is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
                ? System.Windows.Media.VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return false;
    }
}