// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Navegacion;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Los pasos seguidos del flujo de firma que hay en la pila (Colocar, o Colocar y Confirmar, o Confirmar solo). Es el
/// parámetro de <see cref="FlujoDeFirmaPage"/> en el Frame de la ventana; la navegación lo actualiza, así que al volver
/// a la página desde otra pantalla (Importar, Crear firma, Verificar) muestra el paso en que se quedó.
/// </summary>
internal sealed class TramoDelFlujo
{
    /// <summary>Los ViewModels de los pasos, del primero al visible.</summary>
    public List<object> ViewModels { get; } = [];

    /// <summary>El paso que se ve.</summary>
    public object Visible => ViewModels[^1];
}

/// <summary>
/// El flujo de firma como una sola pantalla: la franja fija (documento, pasos y Cancelar) y un Frame interior con el
/// paso visible. Colocar y Confirmar viven en ese Frame; al cambiar de uno a otro solo se desliza el contenido.
/// </summary>
public sealed partial class FlujoDeFirmaPage : Page
{
    // ViewModel de un paso → su página en el Frame interior.
    private static readonly Dictionary<Type, Type> PaginasDePaso = new()
    {
        [typeof(ColocarViewModel)] = typeof(ColocarPage),
        [typeof(ConfirmarViewModel)] = typeof(ConfirmarPage),
    };

    private IPasoDeLaFirma? _paso;

    public FlujoDeFirmaPage()
    {
        InitializeComponent();
        Cancelar.Content = TextosDeLosPasos.Cancelar;
    }

    /// <summary>Si el ViewModel es un paso del flujo de firma y se muestra dentro de esta página.</summary>
    internal static bool EsUnPaso(object viewModel) => PaginasDePaso.ContainsKey(viewModel.GetType());

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnNavigatedTo(e);

        // La transición ya la hace el Frame de la ventana con la página entera.
        Mostrar(((TramoDelFlujo)e.Parameter).Visible, new SuppressNavigationTransitionInfo());
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        Enlazar(null);
        base.OnNavigatedFrom(e);
    }

    /// <summary>Muestra el paso de <paramref name="viewModel"/> bajo la franja, que solo cambia de estado.</summary>
    internal void Mostrar(object viewModel, NavigationTransitionInfo transicion)
    {
        Interior.Navigate(PaginasDePaso[viewModel.GetType()], viewModel, transicion);

        // Volver lo decide la pila de Presentation; el Frame interior no guarda historia.
        Interior.BackStack.Clear();
        Enlazar((IPasoDeLaFirma)viewModel);
    }

    private void Enlazar(IPasoDeLaFirma? paso)
    {
        if (_paso is not null)
        {
            _paso.PropertyChanged -= Paso_PropertyChanged;
        }

        _paso = paso;
        if (paso is null)
        {
            return;
        }

        paso.PropertyChanged += Paso_PropertyChanged;
        NombreDelDocumento.Text = paso.NombreDelDocumento;
        Pasos.PasoActual = paso.NumeroDePaso;
    }

    private void Paso_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IPasoDeLaFirma.NombreDelDocumento) && _paso is not null)
        {
            NombreDelDocumento.Text = _paso.NombreDelDocumento;
        }
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => _paso?.CancelarCommand.Execute(null);
}
