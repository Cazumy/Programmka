using Programmka.Services;
using Programmka.ViewModels;
using Programmka.Views;
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Windows;

namespace Programmka;

public partial class App : Application
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(30) };
    private TextWriterTraceListener? _fileLog;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        InitializeLogging();
        Middleware.CommandMiddleware.OnError += (command, error) =>
            Trace.TraceError("{0}: {1}", command, error);

        SystemOperationErrors.Failed += ShowSystemOperationError;

        var viewModel = new MainViewModel(new AppUpdaterService(_httpClient));
        MainWindow = new MainWindow(viewModel);
        MainWindow.Show();
    }

    private void InitializeLogging()
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programmka", "Logs");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "programmka.log");
            if (File.Exists(path) && new FileInfo(path).Length >= 1024 * 1024)
                File.Move(path, path + ".old", overwrite: true);

            _fileLog = new TextWriterTraceListener(new StreamWriter(path, append: true));
            _fileLog.TraceOutputOptions = TraceOptions.DateTime;
            Trace.Listeners.Add(_fileLog);
            Trace.AutoFlush = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Could not open the application log: {0}", error.Message);
        }
    }

    private void ShowSystemOperationError(Exception error) =>
        Dispatcher.BeginInvoke(() => MessageBox.Show(MainWindow, error.Message, "Programmka",
            MessageBoxButton.OK, MessageBoxImage.Error));

    protected override void OnExit(ExitEventArgs e)
    {
        SystemOperationErrors.Failed -= ShowSystemOperationError;
        _httpClient.Dispose();
        if (_fileLog is not null)
        {
            Trace.Listeners.Remove(_fileLog);
            _fileLog.Dispose();
        }

        base.OnExit(e);
    }
}
