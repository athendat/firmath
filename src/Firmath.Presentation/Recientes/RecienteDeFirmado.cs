// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Recientes;

/// <summary>Un firmado de la lista "Firmados hace poco".</summary>
/// <param name="Ruta">Dónde está el firmado.</param>
/// <param name="Nombre">El nombre del archivo, tal como se guardó.</param>
/// <param name="Pagina">La página de la firma visible, o null si la firma es invisible.</param>
/// <param name="Fecha">Cuándo se firmó.</param>
public sealed record RecienteDeFirmado(string Ruta, string Nombre, int? Pagina, DateTimeOffset Fecha);

/// <summary>
/// Dónde se guardan los recientes. Solo guarda y lee la lista completa; las reglas (máximo 10, el
/// más reciente primero) están en <see cref="PoliticaDeRecientes"/>.
/// </summary>
public interface IRecentDocumentsStore
{
    /// <summary>Los recientes guardados, el más reciente primero. Vacía si no hay ninguno.</summary>
    IReadOnlyList<RecienteDeFirmado> Leer();

    /// <summary>Reemplaza la lista guardada.</summary>
    void Guardar(IReadOnlyList<RecienteDeFirmado> recientes);
}

/// <summary>Las reglas de "Firmados hace poco", en Presentation y no en cada almacén.</summary>
internal static class PoliticaDeRecientes
{
    /// <summary>Cuántos firmados se recuerdan.</summary>
    public const int Maximo = 10;

    /// <summary>Pone el firmado al principio y descarta los más antiguos por encima del máximo.</summary>
    public static IReadOnlyList<RecienteDeFirmado> Anadir(IReadOnlyList<RecienteDeFirmado> actuales, RecienteDeFirmado nuevo) =>
        [nuevo, .. actuales.Take(Maximo - 1)];

    /// <summary>Quita los recientes de esa ruta (el archivo ya no existe).</summary>
    public static IReadOnlyList<RecienteDeFirmado> Quitar(IReadOnlyList<RecienteDeFirmado> actuales, string ruta) =>
        [.. actuales.Where(r => !string.Equals(r.Ruta, ruta, StringComparison.OrdinalIgnoreCase))];
}
