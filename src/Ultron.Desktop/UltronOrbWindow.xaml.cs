using System.Windows;

namespace Ultron.Desktop;

public partial class UltronOrbWindow : Window
{
    private readonly MainWindow _mainWindow;

    public UltronOrbWindow(MainWindow mainWindow)
    {
        InitializeComponent();
        _mainWindow = mainWindow;
        Loaded += (_, _) =>
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 18;
            Top = workArea.Bottom - Height - 18;
        };
    }

    private void OpenMainWindow_Click(object sender, RoutedEventArgs e)
    {
        _mainWindow.ShowFromTray();
    }
}
