// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.Json;
using System.Text.Json.Serialization;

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

/// <summary>
/// La forma del JSON. Los campos que faltan usan el valor predeterminado al leer. El tema se guarda por su nombre; se lee
/// como <see cref="object"/> para que un valor que no es texto (o de una versión anterior) no tire el resto del archivo: cualquier
/// cosa que no sea «Claro» ni «Oscuro» se lee como Sistema.
/// </summary>
internal sealed record DatosDeAjustes(
    string? CarpetaDeFirmados,
    string? SufijoDelFirmado,
    bool? RecordarColocacion,
    bool? AnadirSelloDeTiempo,
    string? DireccionDelSello,
    EstadoDeVentana? Ventana = null,
    [property: JsonPropertyName("Tema")] object? TemaGuardado = null)
{
    public static DatosDeAjustes De(AjustesDeUsuario a) => new(
        a.CarpetaDeFirmados, a.SufijoDelFirmado, a.RecordarColocacion, a.AnadirSelloDeTiempo, a.DireccionDelSello, a.Ventana, a.Tema.ToString());

    public AjustesDeUsuario A(AjustesDeUsuario p) => new(
        CarpetaDeFirmados ?? p.CarpetaDeFirmados,
        SufijoDelFirmado ?? p.SufijoDelFirmado,
        RecordarColocacion ?? p.RecordarColocacion,
        AnadirSelloDeTiempo ?? p.AnadirSelloDeTiempo,
        DireccionDelSello ?? p.DireccionDelSello,
        Ventana,
        LeerTema(TemaGuardado));

    private static Tema LeerTema(object? guardado) => guardado is JsonElement { ValueKind: JsonValueKind.String } texto
        ? texto.GetString() switch
        {
            nameof(Tema.Claro) => Tema.Claro,
            nameof(Tema.Oscuro) => Tema.Oscuro,
            _ => Tema.Sistema,
        }
        : Tema.Sistema;
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(DatosDeAjustes))]
internal sealed partial class ContextoDeAjustes : JsonSerializerContext;
