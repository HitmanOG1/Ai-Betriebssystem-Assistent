using System.Windows;
using Ultron.Desktop.Services;

namespace Ultron.Desktop;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Contains("--remove-startup", StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var startup = new WindowsStartupService();
                if (startup.IsEnabled)
                {
                    startup.SetEnabled(false);
                }
                Shutdown();
            }
            catch (Exception exception)
            {
                System.Windows.MessageBox.Show(
                    $"ULTRON konnte seinen Autostart-Eintrag nicht entfernen: {exception.Message}",
                    "ULTRON AI",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(-1);
            }

            return;
        }

        base.OnStartup(e);
        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        var orbWindow = new UltronOrbWindow(mainWindow);
        orbWindow.Show();
        if (!e.Args.Contains("--background", StringComparer.OrdinalIgnoreCase))
        {
            mainWindow.Show();
        }
    }
}
