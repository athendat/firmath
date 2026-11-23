// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;

using Firmath.Core.Firma;
using Firmath.Core.Pdf;

namespace Firmath.Infrastructure.Ajustes;

/// <summary>
/// La colocación recordada en un JSON junto a los ajustes. Escribe en un temporal y lo mueve encima, para que un fallo a
/// mitad no deje el archivo a medias. Compartida por Windows y Android: no depende de ninguna plataforma.
/// </summary>
public sealed class ArchivoDeColocacionRecordada(string ruta) : IColocacionRecordadaStore
{
    private static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    /// <inheritdoc />
    public ColocacionRecordada? Leer()
    {
        if (!File.Exists(ruta))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<DatosDeColocacion>(File.ReadAllText(ruta), Opciones)?.A();
        }
        catch (JsonException)
        {
            // Un archivo dañado no impide usar la app: simplemente no hay colocación recordada.
            return null;
        }
    }

    /// <inheritdoc />
    public void Guardar(ColocacionRecordada colocacion)
    {
        ArgumentNullException.ThrowIfNull(colocacion);
        var carpeta = Path.GetDirectoryName(Path.GetFullPath(ruta))!;
        Directory.CreateDirectory(carpeta);
        var temporal = Path.Combine(carpeta, $".colocacion-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporal, JsonSerializer.Serialize(DatosDeColocacion.De(colocacion), Opciones));
            File.Move(temporal, ruta, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporal))
            {
                File.Delete(temporal);
            }
        }
    }
}

/// <summary>
/// La forma del JSON: la colocación aplanada y las medidas de la página. <see cref="Rotacion"/> es nullable para que un
/// colocacion.json anterior a la rotación (sin esa clave) se lea como giro 0.
/// </summary>
internal sealed record DatosDeColocacion(
    int Pagina,
    double Izquierda,
    double Abajo,
    double Derecha,
    double Arriba,
    int NumeroDePaginas,
    double AnchoPagina,
    double AltoPagina,
    int? Rotacion)
{
    public static DatosDeColocacion De(ColocacionRecordada c) => new(
        c.Colocacion.Pagina,
        c.Colocacion.Rectangulo.Izquierda,
        c.Colocacion.Rectangulo.Abajo,
        c.Colocacion.Rectangulo.Derecha,
        c.Colocacion.Rectangulo.Arriba,
        c.NumeroDePaginas,
        c.AnchoPagina,
        c.AltoPagina,
        c.Rotacion);

    public ColocacionRecordada A() => new(
        new Colocacion(Pagina, new CajaPdf(Izquierda, Abajo, Derecha, Arriba)),
        NumeroDePaginas,
        AnchoPagina,
        AltoPagina,
        Rotacion ?? 0);
}
