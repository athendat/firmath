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
    private bool _oscuro;

    /// <summary>Si el sistema admite Mica (Windows 11).</summary>
    public static bool Disponible => MicaController.IsSupported();

    /// <summary>Tiñe el Mica con el papel del tema efectivo.</summary>
    public void AplicarTema(bool oscuro)
    {
        _oscuro = oscuro;
        Tenir();
    }

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(connectedTarget, xamlRoot);
        _configuracion = GetDefaultSystemBackdropConfiguration(connectedTarget, xamlRoot);
        _mica = new MicaController { Kind = MicaKind.Base };
        Tenir();
        _mica.SetSystemBackdropConfiguration(_configuracion);
        _mica.AddSystemBackdropTarget(connectedTarget);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        base.OnTargetDisconnected(disconnectedTarget);
        _mica?.RemoveSystemBackdropTarget(disconnectedTarget);
        _mica?.Dispose();
        _mica = null;
    }

    private void Tenir()
    {
        if (_mica is null)
        {
            return;
        }

        var papel = _oscuro ? PapelOscuro : PapelClaro;
        _mica.TintColor = papel;
        _mica.TintOpacity = OpacidadDelTinte;
        _mica.LuminosityOpacity = 1f;
        _mica.FallbackColor = papel;
        if (_configuracion is not null)
        {
            _configuracion.Theme = _oscuro ? SystemBackdropTheme.Dark : SystemBackdropTheme.Light;
        }
    }
}
