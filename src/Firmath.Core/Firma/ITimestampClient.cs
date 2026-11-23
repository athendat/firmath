// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;

namespace Firmath.Core.Firma;

/// <summary>
/// Cliente RFC 3161 (Infrastructure). Solo envía la huella de la firma, nunca el documento. No hay dirección por
/// defecto: la da el ajuste «Dirección del servicio de sellado».
/// </summary>
public interface ITimestampClient
{
    /// <summary>
    /// Pide a la TSA de <paramref name="direccion"/> un sello sobre <paramref name="huella"/> y devuelve el token
    /// (TimeStampToken, DER). Lanza ante cualquier fallo (sin red, rechazo o respuesta que no corresponde a la petición):
    /// FirmarDocumento firma entonces sin sello.
    /// </summary>
    byte[] Sellar(Uri direccion, byte[] huella, AlgoritmoHash hash);
}

/// <summary>Qué pasó con el sello de tiempo al firmar.</summary>
public enum EstadoDelSello
{
    /// <summary>El sello estaba apagado o no había dirección: no se intentó la conexión (B-B).</summary>
    NoPedido,

    /// <summary>La firma lleva la hora garantizada por la TSA (B-T).</summary>
    Anadido,

    /// <summary>Se pidió y falló: se firmó igual sin sello (B-B) y hay que avisar («firmado sin sello de tiempo»).</summary>
    Fallido,
}
