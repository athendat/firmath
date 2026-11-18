using Firmath.Presentation.Importar;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

using Windows.System;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Importar certificado. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class ImportarCertificadoPage : Page
{
    public ImportarCertificadoPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public ImportarCertificadoViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (ImportarCertificadoViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }

    private void Zona_DragOver(object sender, DragEventArgs e)
    {
        if (ZonaDeArrastre.Aceptar(e))
        {
            ViewModel.Arrastrando = true;
        }
    }

    private void Zona_DragLeave(object sender, DragEventArgs e) => ViewModel.Arrastrando = false;

    private async void Zona_Drop(object sender, DragEventArgs e)
    {
        ViewModel.Arrastrando = false;
        if (await ZonaDeArrastre.RutaSoltadaAsync(e) is { } ruta)
        {
            await ViewModel.AbrirArchivoAsync(ruta);
        }
    }

    private void CampoContrasena_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && ViewModel.AbrirCertificadoCommand.CanExecute(null))
        {
            ViewModel.AbrirCertificadoCommand.Execute(null);
            e.Handled = true;
        }
    }
}
