using Firmath.Presentation.Certificados;

namespace Firmath.App.Maui.Vistas;

/// <summary>Mis certificados. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class CertificadosPage : ContentPage
{
    public CertificadosPage()
    {
        InitializeComponent();
    }

    // Al volver de Importar hay certificados nuevos.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        (BindingContext as CertificadosViewModel)?.Actualizar();
    }
}
