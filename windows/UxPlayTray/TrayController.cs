using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CyCast;

public sealed class TrayController : IDisposable
{
    private readonly MainWindow _window;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _statusItem;
    private readonly Icon _icon;

    public TrayController(MainWindow window)
    {
        _window = window;
        _window.ServerStatusChanged += OnServerStatusChanged;
        _icon = AppIcon.Load();

        _menu = new ContextMenuStrip();
        _statusItem = new ToolStripMenuItem("Status: Stopped") { Enabled = false };
        _toggleItem = new ToolStripMenuItem("Start server", null, (_, _) => _window.ToggleServer());
        var showItem = new ToolStripMenuItem("Show", null, (_, _) => _window.ShowFromTray());
        var exitItem = new ToolStripMenuItem("Exit", null, (_, _) =>
        {
            if (System.Windows.Application.Current is App app)
            {
                app.RequestShutdown();
            }
        });

        _menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            new ToolStripSeparator(),
            _toggleItem,
            showItem,
            new ToolStripSeparator(),
            exitItem,
        });

        _notifyIcon = new NotifyIcon
        {
            Icon = (Icon)_icon.Clone(),
            Visible = true,
            Text = "CyCast — AirPlay receiver",
            ContextMenuStrip = _menu,
        };

        _notifyIcon.DoubleClick += (_, _) => _window.ShowFromTray();
        UpdateStatus(false);
    }

    private void OnServerStatusChanged(object? sender, bool running)
    {
        UpdateStatus(running);
    }

    private void UpdateStatus(bool running)
    {
        _statusItem.Text = running ? "Status: Running" : "Status: Stopped";
        _toggleItem.Text = running ? "Stop server" : "Start server";
        _notifyIcon.Text = running
            ? "CyCast — receiving AirPlay"
            : "CyCast — AirPlay receiver";
    }

    public void Dispose()
    {
        _window.ServerStatusChanged -= OnServerStatusChanged;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}

internal static class AppIcon
{
    public static Icon Load()
    {
        var icoPath = Path.Combine(AppPaths.AppDirectory, "cycast.ico");
        if (File.Exists(icoPath))
        {
            return new Icon(icoPath);
        }

        var associated = Icon.ExtractAssociatedIcon(
            System.Reflection.Assembly.GetExecutingAssembly().Location!);
        if (associated is not null)
        {
            return associated;
        }

        throw new FileNotFoundException("CyCast icon not found.");
    }
}
