// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;

namespace Firmath.Presentation.Legal;

/// <summary>Constancia de que el usuario aceptó los textos legales: qué versión y cuándo.</summary>
/// <param name="Version">La versión de los textos aceptada (<see cref="TextosLegales.Version"/>).</param>
/// <param name="Fecha">Cuándo se aceptaron, con la hora del equipo.</param>
public sealed record AceptacionDeTextos(string Version, DateTimeOffset Fecha);

/// <summary>Dónde se guarda la última aceptación de los textos legales.</summary>
public interface IAceptacionStore
{
    /// <summary>La última aceptación guardada, o null si nunca se aceptaron.</summary>
    AceptacionDeTextos? Leer();

    void Guardar(AceptacionDeTextos aceptacion);
}

/// <summary>La aceptación en memoria: se pierde al cerrar la app. Para pruebas y como valor por defecto.</summary>
public sealed class AlmacenDeAceptacionEnMemoria : IAceptacionStore
{
    /// <summary>La aceptación guardada.</summary>
    public AceptacionDeTextos? Guardada { get; set; }

    /// <inheritdoc />
    public AceptacionDeTextos? Leer() => Guardada;

    /// <inheritdoc />
    public void Guardar(AceptacionDeTextos aceptacion) => Guardada = aceptacion;
}

/// <summary>
/// La aceptación en un JSON de la carpeta de datos de la app (Windows y Android). Se escribe en un temporal y luego se
/// renombra sobre el original. Un archivo dañado cuenta como no aceptado: se vuelve a pedir.
/// </summary>
public sealed class ArchivoDeAceptacion : IAceptacionStore
{
    private static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    private readonly string _ruta;
    private readonly Lock _cerrojo = new();

    /// <param name="ruta">El archivo JSON donde se guarda la aceptación.</param>
    public ArchivoDeAceptacion(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        _ruta = ruta;
    }

    /// <inheritdoc />
    public AceptacionDeTextos? Leer()
    {
        lock (_cerrojo)
        {
            if (!File.Exists(_ruta))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<AceptacionDeTextos>(File.ReadAllText(_ruta), Opciones);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }

    /// <inheritdoc />
    public void Guardar(AceptacionDeTextos aceptacion)
    {
        ArgumentNullException.ThrowIfNull(aceptacion);
        lock (_cerrojo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_ruta))!);
            var temporal = _ruta + ".tmp";
            File.WriteAllText(temporal, JsonSerializer.Serialize(aceptacion, Opciones));
            File.Move(temporal, _ruta, overwrite: true);
        }
    }
}
