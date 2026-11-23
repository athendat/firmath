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
/// un MicaController propio; al fijar el tinte, los cambios de tema los gestiona la app con
/// <see cref="AplicarTema"/>. En Windows 10 no hay Mica: la ventana pone papel liso.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001", Justification = "El MicaController se libera en OnTargetDisconnected, que es su ciclo de vida.")]
public sealed partial class PapelMicaBackdrop : SystemBackdrop
{
    private const float OpacidadDelTinte = 0.85f;

    // papel en Papel y en Papel nocturno (tokens.json).
    private static readonly Color PapelClaro = Color.FromArgb(0xFF, 0xF8, 0xF5, 0xEE);
    private static readonly Color PapelOscuro = Color.FromArgb(0xFF, 0x14, 0x16, 0x1F);

    private MicaController? _mica;
    private SystemBackdropConfiguration? _configuracion;
    private ICompositionSupportsSystemBackdrop? _destino;
    private bool _oscuro;

    /// <summary>Si el sistema admite Mica (Windows 11).</summary>
    public static bool Disponible => MicaController.IsSupported();

    /// <summary>Tiñe el Mica con el papel del tema efectivo.</summary>
    public void AplicarTema(bool oscuro)
    {
        _oscuro = oscuro;
        if (_configuracion is not null)
        {
            _configuracion.Theme = _oscuro ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
        }

        // El tinte de un MicaController conectado no se puede cambiar en caliente (cerraba la app
        // unos segundos después): se crea un controlador nuevo con el tinte del tema.
        if (_destino is not null)
        {
            Desconectar(_destino);
            Conectar(_destino);
        }
    }

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(connectedTarget, xamlRoot);
        _configuracion = GetDefaultSystemBackdropConfiguration(connectedTarget, xamlRoot);
        _configuracion.Theme = _oscuro ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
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
        var papel = _oscuro ? PapelOscuro : PapelClaro;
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
