// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Temas;
using Firmath.Presentation.Ventana;

namespace Firmath.Presentation.Ajustes;

/// <summary>Los ajustes que el usuario elige en la pantalla Ajustes (glosario: Ajustes guardados).</summary>
public sealed record AjustesDeUsuario(
    string CarpetaDeFirmados,
    string SufijoDelFirmado,
    Tema Tema,
    bool RecordarColocacion,
    bool ComprobarEnLinea,
    bool AnadirSelloDeTiempo,
    string DireccionDelSello,
    EstadoDeVentana? Ventana = null)
{
    /// <summary>
    /// Los valores de la primera vez: la carpeta de la plataforma, "_firmado", tema Papel, Recordar colocación y
    /// Sello de tiempo encendidos, y Comprobar certificados en línea apagado (no sale a la red hasta que el usuario lo enciende).
    /// </summary>
    public static AjustesDeUsuario Predeterminados(string carpetaDeFirmados) =>
        new(carpetaDeFirmados, "_firmado", Tema.Claro, RecordarColocacion: true, ComprobarEnLinea: false, AnadirSelloDeTiempo: true, DireccionDelSello: string.Empty);
}
