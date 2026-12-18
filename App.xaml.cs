using System.Windows;
using ValoSwitch.Services;
using ValoSwitch.ViewModels;

namespace ValoSwitch;

public partial class App : System.Windows.Application
{
    private readonly string _logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VALOSWITCH", "logs", "app.log");
    private DisplayService? _display;
    private SettingsService? _settings;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => AppLog.Write(_logPath, args.ExceptionObject as Exception ?? new Exception("Непредвиденная ошибка процесса."));
        DispatcherUnhandledException += (_, args) => { AppLog.Write(_logPath, args.Exception); args.Handled = true; MessageBox.Show("Произошла ошибка. Подробности записаны в журнал.", "VALOSWITCH", MessageBoxButton.OK, MessageBoxImage.Error); };
        TaskScheduler.UnobservedTaskException += (_, args) => { AppLog.Write(_logPath, args.Exception); args.SetObserved(); };

        _display = new DisplayService();
        _settings = new SettingsService();
        var viewModel = new MainViewModel(_display, _settings, _logPath);
        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
    }
}
