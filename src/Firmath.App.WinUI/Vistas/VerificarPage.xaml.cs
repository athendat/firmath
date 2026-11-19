using Firmath.Presentation.Verificar;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Verificar. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class VerificarPage : Page
{
    public VerificarPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public VerificarViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (VerificarViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
