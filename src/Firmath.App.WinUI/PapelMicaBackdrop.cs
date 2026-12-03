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
/// un MicaController propio. El tinte sigue al esquema actual de la raíz (Papel o Papel nocturno, #53): el único
/// cambio que hace falta al cambiar de tema, junto con el <c>Theme</c> de la configuración.
/// En Windows 10 no hay Mica: la ventana pone papel liso.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001", Justification = "El MicaController se libera en OnTargetDisconnected, que es su ciclo de vida.")]
public sealed partial class PapelMicaBackdrop : SystemBackdrop
{
    private const float OpacidadDelTinte = 0.85f;

    // Color papel de la paleta Papel (tokens.json) y de Papel nocturno (PapelNocturno.xaml, papel-color).
    private static readonly Color PapelClaro = Color.FromArgb(0xFF, 0xF8, 0xF5, 0xEE);
    private static readonly Color PapelOscuro = Color.FromArgb(0xFF, 0x14, 0x16, 0x1F);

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
        }

        Conectar(connectedTarget);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        base.OnTargetDisconnected(disconnectedTarget);
        if (_raiz is not null)
        {
            _raiz.ActualThemeChanged -= AlCambiarElTema;
            _raiz = null;
        }

        Desconectar(disconnectedTarget);
        _destino = null;
    }

    private void Conectar(ICompositionSupportsSystemBackdrop destino)
    {
        var oscuro = EsOscuro();
        _mica = new MicaController
        {
            Kind = MicaKind.Base,
            TintColor = Papel(oscuro),
            TintOpacity = OpacidadDelTinte,
            LuminosityOpacity = 1f,
            FallbackColor = Papel(oscuro),
        };
        AplicarEsquema(oscuro);
        _mica.SetSystemBackdropConfiguration(_configuracion);
        _mica.AddSystemBackdropTarget(destino);
    }

    /// <summary>La raíz cambió de esquema: el mismo controlador toma el tinte y el tema del nuevo esquema.</summary>
    private void AlCambiarElTema(FrameworkElement sender, object args)
    {
        if (_mica is null)
        {
            return;
        }

        var oscuro = EsOscuro();
        _mica.TintColor = Papel(oscuro);
        _mica.FallbackColor = Papel(oscuro);
        AplicarEsquema(oscuro);
    }

    private void AplicarEsquema(bool oscuro)
    {
        if (_configuracion is not null)
        {
            _configuracion.Theme = oscuro ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
        }
    }

    private bool EsOscuro() => _raiz?.ActualTheme == ElementTheme.Dark;

    private static Color Papel(bool oscuro) => oscuro ? PapelOscuro : PapelClaro;

    private void Desconectar(ICompositionSupportsSystemBackdrop destino)
    {
        _mica?.RemoveSystemBackdropTarget(destino);
        _mica?.Dispose();
        _mica = null;
    }
}
