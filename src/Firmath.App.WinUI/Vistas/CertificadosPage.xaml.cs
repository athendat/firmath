using Firmath.Presentation.Certificados;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Mis certificados. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class CertificadosPage : Page
{
    public CertificadosPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public CertificadosViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (CertificadosViewModel)e.Parameter;

        // Al volver de Importar hay certificados nuevos.
        ViewModel.Actualizar();
        base.OnNavigatedTo(e);
    }
}
