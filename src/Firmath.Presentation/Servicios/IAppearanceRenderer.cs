// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;

namespace Firmath.Presentation.Servicios;

/// <summary>Todo lo que hace falta para dibujar la apariencia: lo que creó el usuario y las líneas de datos.</summary>
public sealed record SolicitudDeApariencia(
    TipoDeApariencia Tipo,
    IReadOnlyList<IReadOnlyList<PuntoDeTrazo>> Trazos,
    double AnchoDelLienzo,
    double AltoDelLienzo,
    string Texto,
    EstiloDeLetra Estilo,
    byte[]? Imagen,
    byte[]? Logo,
    IReadOnlyList<string> Lineas);

/// <summary>
/// Genera el PNG de la apariencia: transparente, a 300 ppp, con el trazo, el texto o la imagen en tinta y,
/// al lado, las líneas de datos. Cada plataforma lo implementa con su propio motor de dibujo.
/// </summary>
public interface IAppearanceRenderer
{
    /// <summary>Devuelve los bytes del PNG.</summary>
    Task<byte[]> GenerarPngAsync(SolicitudDeApariencia solicitud);
}
