// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;

using Firmath.Core.Firma;

namespace Firmath.Infrastructure.Firma;

/// <summary>
/// Guarda la apariencia como un archivo JSON local. Se escribe en un temporal y se renombra, para que un
/// corte a mitad no deje el archivo a medias.
/// </summary>
public sealed class AparienciaEnArchivo(string ruta) : IAparienciaStore
{
    private static readonly JsonSerializerOptions Opciones = new() { WriteIndented = false };

    /// <inheritdoc />
    public Apariencia? Cargar()
    {
        try
        {
            return File.Exists(ruta)
                ? JsonSerializer.Deserialize<Apariencia>(File.ReadAllBytes(ruta), Opciones)
                : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Un archivo ilegible vale como no tener apariencia: el usuario la crea de nuevo.
            return null;
        }
    }

    /// <inheritdoc />
    public void Guardar(Apariencia apariencia)
    {
        ArgumentNullException.ThrowIfNull(apariencia);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ruta))!);
        var temporal = ruta + ".tmp";
        File.WriteAllBytes(temporal, JsonSerializer.SerializeToUtf8Bytes(apariencia, Opciones));
        File.Move(temporal, ruta, overwrite: true);
    }
}
