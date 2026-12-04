// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

using Windows.UI;

namespace Firmath.App.WinUI;

/// <summary>
/// Mica teñido con papel (opacidad 0,85). MicaBackdrop no deja cambiar el tinte, así que se usa
/// un MicaController propio. El tinte sigue al esquema actual de la raíz (Papel o Papel nocturno, #53): el color sale del
/// diccionario de tema (<c>papel-color</c>) y el <c>Theme</c> de la configuración cambia con él.
/// En Windows 10 no hay Mica: la ventana pone papel liso.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001", Justification = "El MicaController se libera en OnTargetDisconnected, que es su ciclo de vida.")]
public sealed partial class PapelMicaBackdrop : SystemBackdrop
{
    private const float OpacidadDelTinte = 0.85f;

    // Color fijo: respaldo por si el diccionario no tiene el color. Son los mismos valores que papel-color de Papel y Papel nocturno.
    private static readonly Color PapelClaroRespaldo = Color.FromArgb(0xFF, 0xF8, 0xF5, 0xEE);
    // Color fijo: respaldo oscuro, por el mismo motivo que el claro.
    private static readonly Color PapelOscuroRespaldo = Color.FromArgb(0xFF, 0x14, 0x16, 0x1F);

    private MicaController? _mica;
    private SystemBackdropConfiguration? _configuracion;
    private ICompositionSupportsSystemBackdrop? _destino;
    private FrameworkElement? _raiz;

    /// <summary>Si el sistema admite Mica (Windows 11).</summary>
    public static bool Disponible => MicaController.IsSupported();

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(connectedTarget, xamlRoot);
        _configuracion = GetDefaultSystemBackdropConfiguration(connectedTarget, xamlRoot);
        _destino = connectedTarget;
        _raiz = xamlRoot.Content as FrameworkElement;
        if (_raiz is not null)
        {
            _raiz.ActualThemeChanged += AlCambiarElTema;
            _raiz.Loaded += AlCargarLaRaiz;
        }

        Conectar(connectedTarget);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        base.OnTargetDisconnected(disconnectedTarget);
        if (_raiz is not null)
        {
            _raiz.ActualThemeChanged -= AlCambiarElTema;
            _raiz.Loaded -= AlCargarLaRaiz;
            _raiz = null;
        }

        Desconectar(disconnectedTarget);
        _destino = null;
    }

    private void Conectar(ICompositionSupportsSystemBackdrop destino)
    {
        _mica = new MicaController
        {
            Kind = MicaKind.Base,
            TintOpacity = OpacidadDelTinte,
            LuminosityOpacity = 1f,
        };
        Sincronizar();
        _mica.SetSystemBackdropConfiguration(_configuracion);
        _mica.AddSystemBackdropTarget(destino);
    }

    /// <summary>La raíz cambió de esquema: el mismo controlador toma el tinte y el tema del nuevo esquema.</summary>
    private void AlCambiarElTema(FrameworkElement sender, object args) => Sincronizar();

    /// <summary>Al cargarse la raíz se vuelve a sincronizar, por si el tema se aplicó antes de que existiera la ventana.</summary>
    private void AlCargarLaRaiz(object sender, RoutedEventArgs e) => Sincronizar();

    /// <summary>Pone al controlador el tinte, el color de respaldo y el tema del esquema que la raíz muestra ahora.</summary>
    private void Sincronizar()
    {
        if (_mica is null || _raiz is null)
        {
            return;
        }

        var oscuro = ColoresDelEsquema.EsOscuro(_raiz);
        var papel = ColoresDelEsquema.Leer(oscuro, "papel-color", oscuro ? PapelOscuroRespaldo : PapelClaroRespaldo);
        _mica.TintColor = papel;
        _mica.FallbackColor = papel;
        if (_configuracion is not null)
        {
            _configuracion.Theme = oscuro ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
        }
    }

    private void Desconectar(ICompositionSupportsSystemBackdrop destino)
    {
        _mica?.RemoveSystemBackdropTarget(destino);
        _mica?.Dispose();
        _mica = null;
    }
}
