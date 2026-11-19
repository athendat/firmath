using System.Text.Json;
using System.Text.Json.Serialization;

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Temas;

namespace Firmath.Windows.Common.Ajustes;

/// <summary>
/// <see cref="ISettingsStore"/> de Windows: un JSON (ajustes.json) en la carpeta de datos de la app. Escribe en un
/// temporal y lo mueve encima, para que un fallo a mitad no deje el archivo a medias.
/// </summary>
public sealed class ArchivoDeAjustes(string ruta) : ISettingsStore
{
    /// <inheritdoc />
    public AjustesDeUsuario Cargar(string carpetaPorDefecto)
    {
        ArgumentNullException.ThrowIfNull(carpetaPorDefecto);
        var predeterminados = AjustesDeUsuario.Predeterminados(carpetaPorDefecto);
        if (!File.Exists(ruta))
        {
            return predeterminados;
        }

        try
        {
            var datos = JsonSerializer.Deserialize(File.ReadAllText(ruta), ContextoDeAjustes.Default.DatosDeAjustes);
            return datos is null ? predeterminados : datos.A(predeterminados);
        }
        catch (JsonException)
        {
            // Un archivo dañado no impide usar la app: se vuelve a los valores de la primera vez.
            return predeterminados;
        }
    }

    /// <inheritdoc />
    public void Guardar(AjustesDeUsuario ajustes)
    {
        ArgumentNullException.ThrowIfNull(ajustes);
        var carpeta = Path.GetDirectoryName(Path.GetFullPath(ruta))!;
        Directory.CreateDirectory(carpeta);
        var temporal = Path.Combine(carpeta, $".ajustes-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporal, JsonSerializer.Serialize(DatosDeAjustes.De(ajustes), ContextoDeAjustes.Default.DatosDeAjustes));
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

/// <summary>La forma del JSON. Los campos que faltan usan el valor predeterminado al leer.</summary>
internal sealed record DatosDeAjustes(
    string? CarpetaDeFirmados,
    string? SufijoDelFirmado,
    Tema? Tema,
    bool? RecordarColocacion,
    bool? ComprobarEnLinea,
    bool? AnadirSelloDeTiempo,
    string? DireccionDelSello)
{
    public static DatosDeAjustes De(AjustesDeUsuario a) => new(
        a.CarpetaDeFirmados, a.SufijoDelFirmado, a.Tema, a.RecordarColocacion, a.ComprobarEnLinea, a.AnadirSelloDeTiempo, a.DireccionDelSello);

    public AjustesDeUsuario A(AjustesDeUsuario p) => new(
        CarpetaDeFirmados ?? p.CarpetaDeFirmados,
        SufijoDelFirmado ?? p.SufijoDelFirmado,
        Tema ?? p.Tema,
        RecordarColocacion ?? p.RecordarColocacion,
        ComprobarEnLinea ?? p.ComprobarEnLinea,
        AnadirSelloDeTiempo ?? p.AnadirSelloDeTiempo,
        DireccionDelSello ?? p.DireccionDelSello);
}

[JsonSourceGenerationOptions(WriteIndented = true, Converters = [typeof(JsonStringEnumConverter<Tema>)])]
[JsonSerializable(typeof(DatosDeAjustes))]
internal sealed partial class ContextoDeAjustes : JsonSerializerContext;
