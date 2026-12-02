// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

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
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += Pagina_Cargada;
        base.OnNavigatedTo(e);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        Loaded -= Pagina_Cargada;
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        base.OnNavigatedFrom(e);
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

    // Un certificado recibido de fuera llega ya en la fase de la contraseña, antes de que exista el campo: enfocarlo
    // antes de la carga no hace nada, así que se enfoca al cargar la página.
    private void Pagina_Cargada(object sender, RoutedEventArgs e)
    {
        Loaded -= Pagina_Cargada;
        if (ViewModel.Fase == FaseDeImportacion.EscribirContrasena)
        {
            CampoContrasena.Focus(FocusState.Programmatic);
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ImportarCertificadoViewModel.EnfocarContrasena) && ViewModel.EnfocarContrasena)
        {
            CampoContrasena.Focus(FocusState.Programmatic);
            ViewModel.EnfocarContrasena = false;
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
