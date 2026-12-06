// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>La Mesa. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class MesaPage : Page
{
    public MesaPage()
    {
        InitializeComponent();
    }

    /// <summary>Alto de la zona de arrastre: el recurso con recientes o el de sin ellos.</summary>
    private double AltoDeLaZona(bool hayRecientes) =>
        (double)Resources[hayRecientes ? "alto-zona-con-recientes" : "alto-zona-sin-recientes"];

    /// <summary>El ViewModel de la Mesa.</summary>
    public MesaViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (MesaViewModel)e.Parameter;

        // Al volver de Mis certificados o de Importar, la etiqueta y el aviso pueden haber cambiado.
        ViewModel.Actualizar();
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
            await ViewModel.AbrirPdfAsync(ruta);
        }
    }

    // «elige un archivo» es un Hyperlink dentro del texto (subrayado y en la misma línea), y Hyperlink no tiene Command.
    private void Elegir_Click(Hyperlink sender, HyperlinkClickEventArgs args) => ViewModel.ElegirPdfCommand.Execute(null);

    // Dentro de una plantilla tipada el comando no se alcanza con x:Bind: cada fila lleva su reciente en Tag.
    private void Reciente_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is RecienteDeMesa reciente)
        {
            ViewModel.AbrirRecienteCommand.Execute(reciente);
        }
    }
}
