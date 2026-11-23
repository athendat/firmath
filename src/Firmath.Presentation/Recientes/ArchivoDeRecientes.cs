// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;

namespace Firmath.Presentation.Recientes;

/// <summary>
/// Los firmados recientes en un JSON de la carpeta de datos de la app (Windows y Android). Se escribe en un temporal y luego se renombra sobre el
/// original, así que un corte a mitad de escritura no deja la lista a medias.
/// </summary>
public sealed class ArchivoDeRecientes : IRecentDocumentsStore
{
    private static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    private readonly string _ruta;
    private readonly Lock _cerrojo = new();

    /// <param name="ruta">El archivo JSON donde se guarda la lista.</param>
    public ArchivoDeRecientes(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        _ruta = ruta;
    }

    /// <inheritdoc />
    public IReadOnlyList<RecienteDeFirmado> Leer()
    {
        lock (_cerrojo)
        {
            if (!File.Exists(_ruta))
            {
                return [];
            }

            try
            {
                var registros = JsonSerializer.Deserialize<List<RegistroDeReciente>>(File.ReadAllText(_ruta), Opciones);
                return registros is null
                    ? []
                    : [.. registros.Select(r => new RecienteDeFirmado(r.Ruta, r.Nombre, r.Pagina, r.Fecha))];
            }
            catch (JsonException)
            {
                // Un archivo dañado no debe impedir abrir la Mesa: la lista empieza vacía.
                return [];
            }
        }
    }

    /// <inheritdoc />
    public void Guardar(IReadOnlyList<RecienteDeFirmado> recientes)
    {
        ArgumentNullException.ThrowIfNull(recientes);
        lock (_cerrojo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_ruta)!);
            var temporal = _ruta + ".tmp";
            var registros = recientes.Select(r => new RegistroDeReciente(r.Ruta, r.Nombre, r.Pagina, r.Fecha)).ToList();
            File.WriteAllText(temporal, JsonSerializer.Serialize(registros, Opciones));
            File.Move(temporal, _ruta, overwrite: true);
        }
    }

    internal sealed record RegistroDeReciente(string Ruta, string Nombre, int? Pagina, DateTimeOffset Fecha);
}
