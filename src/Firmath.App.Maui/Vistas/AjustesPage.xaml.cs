// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.Maui.Vistas;

/// <summary>Ajustes. La navegación le asigna su ViewModel como BindingContext.</summary>
public partial class AjustesPage : ContentPage
{
    // Duración del deslizamiento del indicador del Tema, en milisegundos.
    private const uint DuracionDelIndicador = 220;

    public AjustesPage()
    {
        InitializeComponent();
    }

    // Al cambiar el ancho (primera medida, giro de pantalla) el indicador toma el ancho de un segmento y se coloca sin animar.
    private void AlCambiarElAnchoDelTema(object? sender, EventArgs e)
    {
        var ancho = AnchoDeSegmento();
        if (ancho <= 0)
        {
            return;
        }

        IndicadorDeTema.WidthRequest = ancho;
        IndicadorDeTema.HorizontalOptions = LayoutOptions.Start;
        IndicadorDeTema.TranslationX = ColumnaElegida() * ancho;
    }

    // Al elegir una opción, el indicador se desliza hasta su columna. Solo reacciona el RadioButton que se marca: el que se
    // desmarca también dispara CheckedChanged.
    private async void AlElegirTema(object? sender, CheckedChangedEventArgs e)
    {
        var ancho = AnchoDeSegmento();
        if (!e.Value || sender is not RadioButton segmento || ancho <= 0)
        {
            return;
        }

        IndicadorDeTema.CancelAnimations();
        await IndicadorDeTema.TranslateToAsync(Grid.GetColumn(segmento) * ancho, 0, DuracionDelIndicador, Easing.CubicOut).ConfigureAwait(true);
    }

    private double AnchoDeSegmento() => SegmentosDeTema.Width / SegmentosDeTema.ColumnDefinitions.Count;

    private int ColumnaElegida() =>
        SegmentosDeTema.Children.OfType<RadioButton>().Where(r => r.IsChecked).Select(Grid.GetColumn).FirstOrDefault();
}
