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
    bool AnadirSelloDeTiempo,
    string DireccionDelSello,
    EstadoDeVentana? Ventana = null)
{
    /// <summary>
    /// Los valores de la primera vez: la carpeta de la plataforma, "_firmado", tema Papel, y Recordar colocación y
    /// Sello de tiempo encendidos. Ningún ajuste saca la firma ni la verificación a la red (ADR 0006).
    /// </summary>
    public static AjustesDeUsuario Predeterminados(string carpetaDeFirmados) =>
        new(carpetaDeFirmados, "_firmado", Tema.Claro, RecordarColocacion: true, AnadirSelloDeTiempo: true, DireccionDelSello: string.Empty);
}
