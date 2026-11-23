// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation;

/// <summary>Fechas escritas como en el diseño, sin depender de la cultura del equipo y en la hora local (no en UTC).</summary>
internal static class FechasEnEspanol
{
    private static readonly string[] Meses =
        ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];

    private static readonly string[] MesesCortos =
        ["ene.", "feb.", "mar.", "abr.", "may.", "jun.", "jul.", "ago.", "sept.", "oct.", "nov.", "dic."];

    /// <summary>«2 de diciembre» (la Mesa).</summary>
    public static string DiaYMes(DateTimeOffset fecha)
    {
        fecha = fecha.ToLocalTime();
        return $"{fecha.Day} de {Meses[fecha.Month - 1]}";
    }

    /// <summary>«2 de diciembre de 2026» (Mis certificados).</summary>
    public static string Larga(DateTimeOffset fecha) => $"{DiaYMes(fecha)} de {fecha.ToLocalTime().Year}";

    /// <summary>«mar. 2028» (la etiqueta de la cabecera).</summary>
    public static string MesCorto(DateTimeOffset fecha)
    {
        fecha = fecha.ToLocalTime();
        return $"{MesesCortos[fecha.Month - 1]} {fecha.Year}";
    }

    /// <summary>«marzo de 2028» (el texto accesible de la etiqueta).</summary>
    public static string MesYAnio(DateTimeOffset fecha)
    {
        fecha = fecha.ToLocalTime();
        return $"{Meses[fecha.Month - 1]} de {fecha.Year}";
    }
}
