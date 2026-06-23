using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace CyCast;

public partial class App : System.Windows.Application
{
    private TrayController? _tray;
    private MainWindow? _mainWindow;
    private static Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            ShowFatalError(args.Exception);
            args.Handled = true;
            RequestShutdown();
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                ShowFatalError(ex);
            }
        };

        const string mutexName = "CyCast.SingleInstance";
        _mutex = new Mutex(true, mutexName, out var createdNew);
        if (!createdNew)
        {
            if (!NativeMethods.ActivateExistingWindow())
            {
                ShowFatalError(new InvalidOperationException(
                    "CyCast is already running. Check the system tray near the clock."));
            }
            Shutdown();
            return;
        }

        try
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);

            _mainWindow = new MainWindow();
            _tray = new TrayController(_mainWindow);
            _mainWindow.Closing += (_, args) =>
            {
                args.Cancel = true;
                _mainWindow.HideToTray();
            };

            MainWindow = _mainWindow;
            _mainWindow.Show();
            _mainWindow.Activate();
            _mainWindow.StartServer();
        }
        catch (Exception ex)
        {
            ShowFatalError(ex);
            RequestShutdown();
        }
    }

    public void RequestShutdown()
    {
        _tray?.Dispose();
        _mainWindow?.ForceClose();
        _mutex?.ReleaseMutex();
        Shutdown();
    }

    private static void ShowFatalError(Exception ex)
    {
        System.Windows.MessageBox.Show(
            ex.Message,
            "CyCast failed to start",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
