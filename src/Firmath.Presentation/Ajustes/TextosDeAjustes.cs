// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Los textos de Ajustes que cambian según la plataforma: dónde se guardan los firmados y adónde no llega el
/// documento (el PC o el teléfono). Cada plataforma registra los suyos.
/// </summary>
public interface ITextosDeAjustes
{
    /// <summary>La etiqueta de la fila de la carpeta de los firmados.</summary>
    string CarpetaEtiqueta { get; }

    /// <summary>
    /// La carpeta tal como se muestra, o null para mostrar la carpeta guardada. En el teléfono es «Archivos › FIRMATH › Firmados».
    /// </summary>
    string? CarpetaFija { get; }

    /// <summary>Si el usuario puede elegir otra carpeta (en Windows sí; en Android los firmados van siempre a la misma).</summary>
    bool PuedeCambiarCarpeta { get; }

    string TemaAyuda { get; }

    string ComprobarAyuda { get; }

    string SelloAyuda { get; }
}

/// <summary>Los textos de Windows.</summary>
public sealed class TextosDeAjustesDeEscritorio : ITextosDeAjustes
{
    public string CarpetaEtiqueta => Textos.Ajustes_CarpetaEtiqueta;

    public string? CarpetaFija => null;

    public bool PuedeCambiarCarpeta => true;

    public string TemaAyuda => Textos.Ajustes_TemaAyuda;

    public string ComprobarAyuda => Textos.Ajustes_ComprobarAyuda;

    public string SelloAyuda => Textos.Ajustes_SelloAyuda;
}

/// <summary>
/// Los textos de Android, del diseño móvil. La ayuda del sello de tiempo no está en el diseño: es la de escritorio con
/// «teléfono» en lugar de «PC».
/// </summary>
public sealed class TextosDeAjustesMovil : ITextosDeAjustes
{
    public string CarpetaEtiqueta => Textos.MovilVerificar_AjustesCarpetaEtiqueta;

    public string? CarpetaFija => Textos.Movil_CarpetaDeFirmados;

    public bool PuedeCambiarCarpeta => false;

    public string TemaAyuda => Textos.MovilVerificar_AjustesTemaAyuda;

    public string ComprobarAyuda => Textos.MovilVerificar_AjustesComprobarAyuda;

    public string SelloAyuda => Textos.MovilVerificar_AjustesSelloAyuda;
}
