using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace Ultron.Desktop;

public partial class MainWindow : Window
{
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly System.Drawing.Icon _appIcon;
    private readonly Stream _iconResourceStream;
    private bool _exitRequested;

    public MainWindow()
    {
        InitializeComponent();
        (_appIcon, _iconResourceStream) = LoadApplicationIcon();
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
            _appIcon.Dispose();
            _iconResourceStream.Dispose();
            if (DataContext is IDisposable disposable)
            {
                disposable.Dispose();
            }
        };
    }

    private Forms.NotifyIcon CreateTrayIcon()
    {
        var openItem = new Forms.ToolStripMenuItem("ULTRON AI öffnen");
        openItem.Click += (_, _) => Dispatcher.BeginInvoke(ShowFromTray);

        var exitItem = new Forms.ToolStripMenuItem("Beenden");
        exitItem.Click += (_, _) => Dispatcher.BeginInvoke(ExitApplication);

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(openItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        return new Forms.NotifyIcon
        {
            Text = "ULTRON AI",
            Icon = _appIcon,
            ContextMenuStrip = menu,
            Visible = true
        };
    }

    private static (System.Drawing.Icon Icon, Stream Stream) LoadApplicationIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/ultron.ico"))
            ?? throw new InvalidOperationException("Das ULTRON-Anwendungssymbol konnte nicht geladen werden.");
        try
        {
            return (new System.Drawing.Icon(resource.Stream), resource.Stream);
        }
        catch
        {
            resource.Stream.Dispose();
            throw;
        }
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

    public void ShowFromTray()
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
        System.Windows.Application.Current.Shutdown();
    }

    private void SaveApiKey_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.MainViewModel viewModel
            && viewModel.SaveOpenAiApiKey(ApiKeyInput.Password))
        {
            ApiKeyInput.Clear();
        }
    }

    private void SaveAiSettings_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.MainViewModel viewModel)
        {
            viewModel.SaveAiSettings();
        }
    }
}
