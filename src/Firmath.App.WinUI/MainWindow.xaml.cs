using Microsoft.UI.Xaml;

namespace Firmath.App.WinUI;

/// <summary>Ventana principal: aloja el Frame donde se navega entre páginas.</summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon("Assets/AppIcon.ico");

        RootFrame.Navigate(typeof(MainPage));
    }
}
