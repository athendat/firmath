// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Firma;

/// <summary>Cómo se creó la apariencia: dibujada, escrita con una letra manuscrita o desde una imagen.</summary>
public enum TipoDeApariencia { Trazo, Texto, Imagen }

/// <summary>Las letras manuscritas entre las que se elige al escribir.</summary>
public enum EstiloDeLetra { Caveat, NothingYouCouldDo, ReenieBeanie }

/// <summary>Un punto del trazo, en las unidades del lienzo donde se dibujó.</summary>
public readonly record struct PuntoDeTrazo(double X, double Y);

/// <summary>
/// Qué datos acompañan a la apariencia. El nombre sale del certificado y la fecha, del reloj; el lugar y el
/// motivo son los textos que escribió el usuario.
/// </summary>
public sealed record OpcionesDeApariencia(
    bool Nombre, bool FechaYHora, bool Lugar, bool Motivo, bool Logo, string LugarTexto, string MotivoTexto)
{
    /// <summary>Las de una apariencia nueva: ningún dato acompaña a la firma hasta que el usuario lo marca.</summary>
    public static OpcionesDeApariencia PorDefecto { get; } = new(false, false, false, false, false, string.Empty, string.Empty);
}

/// <summary>
/// La apariencia de la firma tal como el usuario la creó, y el PNG final que generó la app (a 300 ppp). Los
/// trazos, el texto o la imagen se guardan para poder editarla después sin empezar de cero.
/// </summary>
public sealed record Apariencia(
    TipoDeApariencia Tipo,
    IReadOnlyList<IReadOnlyList<PuntoDeTrazo>> Trazos,
    double AnchoDelLienzo,
    double AltoDelLienzo,
    string Texto,
    EstiloDeLetra Estilo,
    byte[]? Imagen,
    OpcionesDeApariencia Opciones,
    byte[]? Logo,
    byte[] Png);

/// <summary>Dónde se guarda la apariencia (un archivo local en Windows).</summary>
public interface IAparienciaStore
{
    /// <summary>La apariencia guardada, o null si todavía no hay ninguna.</summary>
    Apariencia? Cargar();

    /// <summary>Guarda la apariencia, sustituyendo la anterior.</summary>
    void Guardar(Apariencia apariencia);
}
