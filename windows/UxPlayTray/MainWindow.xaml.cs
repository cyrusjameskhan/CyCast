using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CyCast;

public partial class MainWindow : Window
{
    private readonly UxPlayProcessService _processService = new();
    private bool _forceClose;

    public event EventHandler<bool>? ServerStatusChanged;

    public MainWindow()
    {
        InitializeComponent();
        TrySetWindowIcon();

        var settings = SettingsStore.Current;
        ServerNameBox.Text = settings.ServerName;
        AutoStartCheck.IsChecked = settings.AutoStartServer;

        _processService.StatusChanged += (_, _) => Dispatcher.Invoke(UpdateUi);
        _processService.LogLineReceived += (_, line) => Dispatcher.Invoke(() => AppendLog(line));

        UpdateUi();
    }

    public void StartServer()
    {
        if (_processService.IsRunning)
        {
            return;
        }

        try
        {
            SaveSettings();
            _processService.Start(ServerNameBox.Text);
            AppendLog("Started uxplay-server.exe");
        }
        catch (Exception ex)
        {
            AppendLog("Error: " + ex.Message);
            System.Windows.MessageBox.Show(this, ex.Message, "CyCast", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        UpdateUi();
    }

    public void StopServer()
    {
        _processService.Stop();
            AppendLog("Stopped uxplay-server.exe");
        UpdateUi();
    }

    public void ToggleServer()
    {
        if (_processService.IsRunning)
        {
            StopServer();
        }
        else
        {
            StartServer();
        }
    }

    public void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        ShowInTaskbar = true;
    }

    public void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
    }

    public void ForceClose()
    {
        _forceClose = true;
        _processService.Dispose();
        Close();
    }

    private void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleServer();
    }

    private void SaveSettings()
    {
        SettingsStore.Save(new AppSettings
        {
            ServerName = ServerNameBox.Text.Trim(),
            AutoStartServer = AutoStartCheck.IsChecked == true,
            Msys2Ucrt64Bin = SettingsStore.Current.Msys2Ucrt64Bin,
            HlsPlayerVersion = SettingsStore.Current.HlsPlayerVersion,
        });
    }

    private void UpdateUi()
    {
        var running = _processService.IsRunning;
        StatusText.Text = running ? "Running - waiting for AirPlay" : "Stopped";
        StatusDot.Fill = new SolidColorBrush(running
            ? (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#107C10")!
            : (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#9E9E9E")!);

        ToggleButton.Content = running ? "Stop" : "Start";
        ToggleButton.Background = running
            ? (System.Windows.Media.Brush)FindResource("DangerBrush")
            : (System.Windows.Media.Brush)FindResource("AccentBrush");

        ServerNameBox.IsEnabled = !running;
        ServerStatusChanged?.Invoke(this, running);
    }

    private void AppendLog(string line)
    {
        LogText.Text = string.IsNullOrWhiteSpace(LogText.Text) || LogText.Text == "Ready."
            ? line
            : LogText.Text + Environment.NewLine + line;
    }

    private void TrySetWindowIcon()
    {
        var iconPath = Path.Combine(AppPaths.AppDirectory, "cycast.ico");
        if (!File.Exists(iconPath))
        {
            return;
        }

        Icon = BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
    }

    protected override void OnClosed(EventArgs e)
    {
        if (!_forceClose)
        {
            return;
        }

        base.OnClosed(e);
    }
}
