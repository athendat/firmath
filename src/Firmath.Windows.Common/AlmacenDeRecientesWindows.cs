using System.Text.Json;

using Firmath.Presentation.Recientes;

namespace Firmath.Windows.Common;

/// <summary>
/// Los firmados recientes en un JSON de LocalState. Se escribe en un temporal y luego se renombra sobre el
/// original, así que un corte a mitad de escritura no deja la lista a medias.
/// </summary>
public sealed class AlmacenDeRecientesWindows : IRecentDocumentsStore
{
    private static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    private readonly string _ruta;
    private readonly Lock _cerrojo = new();

    /// <param name="ruta">El archivo JSON donde se guarda la lista.</param>
    public AlmacenDeRecientesWindows(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        _ruta = ruta;
    }

    /// <summary>El almacén en LocalState de la app empaquetada.</summary>
    public static AlmacenDeRecientesWindows ParaLocalState() =>
        new(Path.Combine(global::Windows.Storage.ApplicationData.Current.LocalFolder.Path, "recientes.json"));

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
