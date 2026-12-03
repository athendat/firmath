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
/// un MicaController propio. El papel es siempre el claro: la 1.0 no tiene modo oscuro (ADR 0007).
/// En Windows 10 no hay Mica: la ventana pone papel liso.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001", Justification = "El MicaController se libera en OnTargetDisconnected, que es su ciclo de vida.")]
public sealed partial class PapelMicaBackdrop : SystemBackdrop
{
    private const float OpacidadDelTinte = 0.85f;

    // Papel de Papel (tokens.json).
    private static readonly Color PapelClaro = Color.FromArgb(0xFF, 0xF8, 0xF5, 0xEE);

    private MicaController? _mica;
    private SystemBackdropConfiguration? _configuracion;
    private ICompositionSupportsSystemBackdrop? _destino;

    /// <summary>Si el sistema admite Mica (Windows 11).</summary>
    public static bool Disponible => MicaController.IsSupported();

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(connectedTarget, xamlRoot);
        _configuracion = GetDefaultSystemBackdropConfiguration(connectedTarget, xamlRoot);
        _configuracion.Theme = SystemBackdropTheme.Light;
        _destino = connectedTarget;
        Conectar(connectedTarget);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        base.OnTargetDisconnected(disconnectedTarget);
        Desconectar(disconnectedTarget);
        _destino = null;
    }

    private void Conectar(ICompositionSupportsSystemBackdrop destino)
    {
        var papel = PapelClaro;
        _mica = new MicaController
        {
            Kind = MicaKind.Base,
            TintColor = papel,
            TintOpacity = OpacidadDelTinte,
            LuminosityOpacity = 1f,
            FallbackColor = papel,
        };
        _mica.SetSystemBackdropConfiguration(_configuracion);
        _mica.AddSystemBackdropTarget(destino);
    }

    private void Desconectar(ICompositionSupportsSystemBackdrop destino)
    {
        _mica?.RemoveSystemBackdropTarget(destino);
        _mica?.Dispose();
        _mica = null;
    }
}
