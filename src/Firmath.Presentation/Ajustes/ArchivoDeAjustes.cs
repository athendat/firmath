// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;
using System.Text.Json.Serialization;

using Firmath.Presentation.Temas;
using Firmath.Presentation.Ventana;

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// <see cref="ISettingsStore"/> en un JSON (ajustes.json) en la carpeta de datos de la app (Windows y Android). Escribe en un
/// temporal y lo mueve encima, para que un fallo a mitad no deje el archivo a medias.
/// </summary>
/// <param name="ruta">El archivo de ajustes.</param>
/// <param name="carpetasAntiguas">Las carpetas por defecto de versiones anteriores; por defecto, <see cref="CarpetasDeFirmados.AntiguasPredeterminadas"/>.</param>
public sealed class ArchivoDeAjustes(string ruta, IReadOnlyList<string>? carpetasAntiguas = null) : ISettingsStore
{
    /// <inheritdoc />
    /// <remarks>
    /// Si la carpeta guardada es exactamente una de las antiguas por defecto, se usa <paramref name="carpetaPorDefecto"/>: es un valor
    /// que nunca eligió el usuario. Cualquier otra carpeta guardada se conserva.
    /// </remarks>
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
            if (datos is null)
            {
                return predeterminados;
            }

            var antiguas = carpetasAntiguas ?? CarpetasDeFirmados.AntiguasPredeterminadas;
            if (datos.CarpetaDeFirmados is { } guardada && antiguas.Any(a => CarpetasDeFirmados.SonLaMisma(guardada, a)))
            {
                datos = datos with { CarpetaDeFirmados = null };
            }

            return datos.A(predeterminados);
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
    string? Tema,
    bool? RecordarColocacion,
    bool? AnadirSelloDeTiempo,
    string? DireccionDelSello,
    EstadoDeVentana? Ventana = null)
{
    public static DatosDeAjustes De(AjustesDeUsuario a) => new(
        a.CarpetaDeFirmados, a.SufijoDelFirmado, a.Tema.ToString(), a.RecordarColocacion, a.AnadirSelloDeTiempo, a.DireccionDelSello, a.Ventana);

    public AjustesDeUsuario A(AjustesDeUsuario p) => new(
        CarpetaDeFirmados ?? p.CarpetaDeFirmados,
        SufijoDelFirmado ?? p.SufijoDelFirmado,
        LeerTema(Tema) ?? p.Tema,
        RecordarColocacion ?? p.RecordarColocacion,
        AnadirSelloDeTiempo ?? p.AnadirSelloDeTiempo,
        DireccionDelSello ?? p.DireccionDelSello,
        Ventana);

    /// <summary>
    /// "ComoWindows" es el nombre que tenía la opción Como Windows en versiones anteriores y se sigue leyendo como tal. "Oscuro" (Papel
    /// nocturno) se retiró en la 1.0 (ADR 0007): se lee como Claro.
    /// </summary>
    private static Tema? LeerTema(string? texto) => texto switch
    {
        null => null,
        "ComoWindows" => Temas.Tema.DelSistema,
        "Oscuro" => Temas.Tema.Claro,
        _ when Enum.TryParse<Tema>(texto, out var tema) && Enum.IsDefined(tema) => tema,
        _ => null,
    };
}

[JsonSourceGenerationOptions(WriteIndented = true, Converters = [typeof(JsonStringEnumConverter<Tema>)])]
[JsonSerializable(typeof(DatosDeAjustes))]
internal sealed partial class ContextoDeAjustes : JsonSerializerContext;
