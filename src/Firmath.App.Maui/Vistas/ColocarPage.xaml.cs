// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.App.Maui.Servicios;
using Firmath.App.Maui.Temas;
using Firmath.Core.Verificacion;
using Firmath.Presentation.Colocar;

using Microsoft.Maui.Graphics;

namespace Firmath.App.Maui.Vistas;

/// <summary>
/// Colocar. La navegación le asigna su ViewModel como BindingContext. La hoja se dibuja con <see cref="HojaDeColocar"/> y
/// la mueven los dedos (<see cref="GestosDeHoja"/>); aquí solo se mantienen al día: la imagen de la página, el zoom al
/// cambiar de página y el color del aviso.
/// </summary>
public partial class ColocarPage : ContentPage
{
    private readonly VisorDeColocar _visor = new();
    private ColocarViewModel? _vm;
    private HojaDeColocar? _hoja;

    public ColocarPage()
    {
        InitializeComponent();
        Hoja.HandlerChanged += (_, _) => ConectarGestos();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null)
        {
            _vm.PropertyChanged -= AlCambiar;
        }

        _hoja?.Dispose();
        _vm = BindingContext as ColocarViewModel;
        _hoja = _vm is null ? null : new HojaDeColocar(_vm, _visor);
        Hoja.Drawable = _hoja;
        if (_vm is not null)
        {
            _vm.PropertyChanged += AlCambiar;
            Ajustar();
            ColorearElAviso();
            MostrarElAviso();
        }

        ConectarGestos();
        Hoja.Invalidate();
    }

    // El visor se ajusta al tamaño de la vista y de la página.
    private void AlCambiarLaHoja(object? sender, EventArgs e) => Ajustar();

    private void Ajustar()
    {
        if (_vm is { AnchoDePagina: > 0, AltoDePagina: > 0 } && Hoja.Width > 0 && Hoja.Height > 0)
        {
            _visor.Ajustar(_vm.AnchoDePagina, _vm.AltoDePagina, Hoja.Width, Hoja.Height);
            Hoja.Invalidate();
        }
    }

    private void AlCambiar(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ColocarViewModel.ImagenDePagina):
                _hoja?.CargarPagina();
                break;
            case nameof(ColocarViewModel.AparienciaPng):
                _hoja?.CargarApariencia();
                break;
            case nameof(ColocarViewModel.AnchoDePagina) or nameof(ColocarViewModel.AltoDePagina):
                // Otra página: entera, centrada y sin zoom.
                Ajustar();
                break;
            case nameof(ColocarViewModel.AvisoEstado):
                ColorearElAviso();
                break;
            case nameof(ColocarViewModel.HayAvisoDeFirmas) or nameof(ColocarViewModel.NoAdmiteMasFirmas):
                MostrarElAviso();
                break;
            default:
                break;
        }

        Hoja.Invalidate();
    }

    // El aviso de firmas, salvo que no admita más: entonces va el error con su salida.
    private void MostrarElAviso() => Aviso.IsVisible = _vm!.HayAvisoDeFirmas && !_vm.NoAdmiteMasFirmas;

    // El aviso va en el color del estado: válida, ámbar (no comprobada) o lacre (con cambios o no válida).
    private void ColorearElAviso()
    {
        var estado = _vm!.AvisoEstado;
        Tokens.Enlazar(AvisoDestacado, Span.TextColorProperty, estado switch { EstadoDeFirma.Valida => "sello-valido", EstadoDeFirma.NoComprobada => "ambar", _ => "lacre" });
        Tokens.Enlazar(Aviso, Border.StrokeProperty, estado switch { EstadoDeFirma.Valida => "sello-valido", EstadoDeFirma.NoComprobada => "ambar", _ => "lacre" });
    }

    private void ConectarGestos()
    {
#if ANDROID
        if (_vm is not null && Hoja.Handler?.PlatformView is Android.Views.View vista)
        {
            vista.SetOnTouchListener(new GestosDeHoja(vista, _vm, _visor, Hoja.Invalidate));
        }
#endif
    }
}
