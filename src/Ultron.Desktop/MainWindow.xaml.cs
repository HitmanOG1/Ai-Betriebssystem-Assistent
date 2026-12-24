using System.ComponentModel;
using System.Windows;
using System.Windows.Forms;

namespace Ultron.Desktop;

public partial class MainWindow : Window
{
    private readonly NotifyIcon _trayIcon;
    private bool _exitRequested;

    public MainWindow()
    {
        InitializeComponent();
        _trayIcon = CreateTrayIcon();
        Closing += OnClosing;
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized && !_exitRequested)
            {
                HideToTray(showNotification: false);
            }
        };
        Loaded += (_, _) =>
        {
            if (Environment.GetCommandLineArgs().Contains("--background", StringComparer.OrdinalIgnoreCase))
            {
                HideToTray(showNotification: false);
            }
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.BeginInvoke(ShowFromTray);
        Closed += (_, _) =>
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            if (DataContext is IDisposable disposable)
            {
                disposable.Dispose();
            }
        };
    }

    private NotifyIcon CreateTrayIcon()
    {
        var openItem = new ToolStripMenuItem("ULTRON AI öffnen");
        openItem.Click += (_, _) => Dispatcher.BeginInvoke(ShowFromTray);

        var exitItem = new ToolStripMenuItem("Beenden");
        exitItem.Click += (_, _) => Dispatcher.BeginInvoke(ExitApplication);

        var menu = new ContextMenuStrip();
        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        return new NotifyIcon
        {
            Text = "ULTRON AI",
            Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_exitRequested)
        {
            return;
        }

        e.Cancel = true;
        HideToTray(showNotification: true);
    }

    private void HideToTray(bool showNotification)
    {
        ShowInTaskbar = false;
        Hide();
        if (showNotification)
        {
            _trayIcon.ShowBalloonTip(
                2500,
                "ULTRON AI läuft weiter",
                "ULTRON bleibt im Infobereich aktiv. Zum Beenden das Tray-Symbol öffnen.",
                ToolTipIcon.Info);
        }
    }

    private void ShowFromTray()
    {
        ShowInTaskbar = true;
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _exitRequested = true;
        Close();
    }
}
