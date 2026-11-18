using Firmath.Presentation.Temas;

namespace Firmath.Presentation.Ajustes;

/// <summary>Los ajustes que el usuario elige en la pantalla Ajustes (glosario: Ajustes guardados).</summary>
public sealed record AjustesDeUsuario(
    string CarpetaDeFirmados,
    string SufijoDelFirmado,
    Tema Tema,
    bool RecordarColocacion,
    bool ComprobarEnLinea,
    bool AnadirSelloDeTiempo,
    string DireccionDelSello)
{
    /// <summary>Los valores de la primera vez: la carpeta de la plataforma, "_firmado", tema del sistema y los interruptores encendidos.</summary>
    public static AjustesDeUsuario Predeterminados(string carpetaDeFirmados) =>
        new(carpetaDeFirmados, "_firmado", Tema.DelSistema, RecordarColocacion: true, ComprobarEnLinea: true, AnadirSelloDeTiempo: true, DireccionDelSello: string.Empty);
}
