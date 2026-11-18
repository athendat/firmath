using Firmath.Presentation.Confirmar;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Confirmar. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class ConfirmarPage : Page
{
    public ConfirmarPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public ConfirmarViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (ConfirmarViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
