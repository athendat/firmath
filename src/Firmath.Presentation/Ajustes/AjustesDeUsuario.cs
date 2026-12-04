// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ventana;

namespace Firmath.Presentation.Ajustes;

/// <summary>Los ajustes que el usuario elige en la pantalla Ajustes (glosario: Ajustes guardados).</summary>
public sealed record AjustesDeUsuario(
    string CarpetaDeFirmados,
    string SufijoDelFirmado,
    bool RecordarColocacion,
    bool AnadirSelloDeTiempo,
    string DireccionDelSello,
    EstadoDeVentana? Ventana = null,
    Tema Tema = Tema.Sistema)
{
    /// <summary>
    /// Los valores de la primera vez: la carpeta de la plataforma, "_firmado", Recordar colocación encendido, Sello de tiempo
    /// apagado (la conexión es opcional: el usuario la activa a mano), y el tema Sistema. Ningún ajuste saca la firma ni la
    /// verificación a la red (ADR 0006). Lo usan la primera instalación, un archivo sin el campo y uno dañado o ilegible.
    /// </summary>
    public static AjustesDeUsuario Predeterminados(string carpetaDeFirmados) =>
        new(carpetaDeFirmados, "_firmado", RecordarColocacion: true, AnadirSelloDeTiempo: false, DireccionDelSello: string.Empty, Tema: Tema.Sistema);
}
