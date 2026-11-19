using System.Text.Json;

using Firmath.Core.Firma;
using Firmath.Core.Pdf;

namespace Firmath.Windows.Common.Ajustes;

/// <summary>
/// La colocación recordada en un JSON junto a los ajustes. Escribe en un temporal y lo mueve encima, para que un fallo a
/// mitad no deje el archivo a medias. Sin dependencias de Windows: Android lo compila desde este mismo archivo.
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

/// <summary>La forma del JSON: la colocación aplanada y las medidas de la página.</summary>
internal sealed record DatosDeColocacion(
    int Pagina,
    double Izquierda,
    double Abajo,
    double Derecha,
    double Arriba,
    int NumeroDePaginas,
    double AnchoPagina,
    double AltoPagina)
{
    public static DatosDeColocacion De(ColocacionRecordada c) => new(
        c.Colocacion.Pagina,
        c.Colocacion.Rectangulo.Izquierda,
        c.Colocacion.Rectangulo.Abajo,
        c.Colocacion.Rectangulo.Derecha,
        c.Colocacion.Rectangulo.Arriba,
        c.NumeroDePaginas,
        c.AnchoPagina,
        c.AltoPagina);

    public ColocacionRecordada A() => new(
        new Colocacion(Pagina, new CajaPdf(Izquierda, Abajo, Derecha, Arriba)),
        NumeroDePaginas,
        AnchoPagina,
        AltoPagina);
}
