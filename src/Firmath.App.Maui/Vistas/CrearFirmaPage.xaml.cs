// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.App.Maui.Servicios;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Movil;

namespace Firmath.App.Maui.Vistas;

/// <summary>
/// Crear mi firma. La navegación le asigna su ViewModel como BindingContext. El lienzo recibe el dedo: los puntos
/// van al ViewModel en las unidades de su lienzo (480 × 240) y el ViewModel los guarda; aquí solo se pintan.
/// </summary>
public partial class CrearFirmaPage : ContentPage
{
    private CrearFirmaViewModel? _vm;
    private readonly LienzoDeFirma _lienzo = new();

    public CrearFirmaPage()
    {
        InitializeComponent();
        Lienzo.Drawable = _lienzo;
        Lienzo.StartInteraction += AlEmpezar;
        Lienzo.DragInteraction += AlArrastrar;
        Lienzo.EndInteraction += AlTerminar;
        Lienzo.CancelInteraction += AlCancelar;
        Lienzo.HandlerChanged += (_, _) => ImpedirQueElScrollSeLleveElDedo();
    }

    // ----- Pestañas, letra y chips -----

    private void AlElegirDibujar(object? sender, EventArgs e) => _vm!.EsDibujar = true;

    private void AlElegirEscribir(object? sender, EventArgs e) => _vm!.EsEscribir = true;

    private void AlElegirImagen(object? sender, EventArgs e) => _vm!.EsImagen = true;

    private void AlElegirCaveat(object? sender, TappedEventArgs e) => _vm!.EsCaveat = true;

    private void AlElegirNothingYouCouldDo(object? sender, TappedEventArgs e) => _vm!.EsNothingYouCouldDo = true;

    private void AlElegirReenieBeanie(object? sender, TappedEventArgs e) => _vm!.EsReenieBeanie = true;

    // Tocar el texto del chip marca o desmarca su casilla (la casilla va antes que el texto, en el mismo contenedor).
    private static void AlTocarUnChip(object? sender, TappedEventArgs e)
    {
        if (sender is Label { Parent: HorizontalStackLayout fila } && fila.Children.OfType<CheckBox>().FirstOrDefault() is { } casilla)
        {
            casilla.IsChecked = !casilla.IsChecked;
        }
    }

    // ----- Imagen: fotografiar el papel o elegir de la galería -----

    private async void AlElegirLaFoto(object? sender, TappedEventArgs e)
    {
        var camara = TextosMovil.Fotografiar;
        var galeria = TextosMovil.ElegirDeLaGaleria;
        var elegido = await DisplayActionSheetAsync(null, TextosMovil.Cancelar, null, camara, galeria).ConfigureAwait(true);
        if (elegido == galeria)
        {
            await _vm!.ElegirImagenCommand.ExecuteAsync(null).ConfigureAwait(true);
        }
        else if (elegido == camara && await SelectorDeImagenesEnAndroid.FotografiarAsync().ConfigureAwait(true) is { } ruta)
        {
            await _vm!.AbrirImagenAsync(ruta).ConfigureAwait(true);
        }
    }

    // ----- Lienzo -----

    // El lienzo mide el ancho de la pantalla y la mitad de alto: la misma proporción (2 : 1) que el lienzo del ViewModel,
    // para que lo que se ve dibujado sea lo que se guarda.
    private void AlCambiarElMarcoDelLienzo(object? sender, EventArgs e)
    {
        var alto = MarcoDelLienzo.Width / 2;
        if (alto > 0 && Math.Abs(MarcoDelLienzo.HeightRequest - alto) > 0.5)
        {
            MarcoDelLienzo.HeightRequest = alto;
        }
    }

    private void AlEmpezar(object? sender, TouchEventArgs e)
    {
        var (x, y) = Punto(e);
        _vm!.IniciarTrazo(x, y);
        Lienzo.Invalidate();
    }

    private void AlArrastrar(object? sender, TouchEventArgs e)
    {
        var (x, y) = Punto(e);
        _vm!.AgregarPunto(x, y);
        Lienzo.Invalidate();
    }

    private async void AlTerminar(object? sender, TouchEventArgs e)
    {
        Lienzo.Invalidate();
        await _vm!.TerminarTrazoAsync().ConfigureAwait(true);
    }

    private async void AlCancelar(object? sender, EventArgs e)
    {
        Lienzo.Invalidate();
        await _vm!.TerminarTrazoAsync().ConfigureAwait(true);
    }

    // De los dp de la vista a las unidades del lienzo del ViewModel.
    private (double X, double Y) Punto(TouchEventArgs e)
    {
        var toque = e.Touches[0];
        var x = Math.Clamp(toque.X, 0, Lienzo.Width) * CrearFirmaViewModel.AnchoDelLienzo / Math.Max(Lienzo.Width, 1);
        var y = Math.Clamp(toque.Y, 0, Lienzo.Height) * CrearFirmaViewModel.AltoDelLienzo / Math.Max(Lienzo.Height, 1);
        return (x, y);
    }

    // Dentro del ScrollView, el gesto vertical del dedo lo roba el desplazamiento: se le prohíbe en cuanto el dedo toca.
    private void ImpedirQueElScrollSeLleveElDedo()
    {
#if ANDROID
        if (Lienzo.Handler?.PlatformView is Android.Views.View vista)
        {
            vista.Touch += (_, e) =>
            {
                if (e.Event?.ActionMasked == Android.Views.MotionEventActions.Down)
                {
                    vista.Parent?.RequestDisallowInterceptTouchEvent(true);
                }

                e.Handled = false;
            };
        }
#endif
    }

    // ----- ViewModel -----

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null)
        {
            _vm.PropertyChanged -= AlCambiar;
        }

        _vm = BindingContext as CrearFirmaViewModel;
        _lienzo.ViewModel = _vm;
        if (_vm is not null)
        {
            _vm.PropertyChanged += AlCambiar;
        }

        Lienzo.Invalidate();
    }

    private void AlCambiar(object? sender, PropertyChangedEventArgs e)
    {
        // Borrar, o la firma guardada que se carga al editar.
        if (e.PropertyName == nameof(CrearFirmaViewModel.Trazos))
        {
            Lienzo.Invalidate();
        }
    }
}
