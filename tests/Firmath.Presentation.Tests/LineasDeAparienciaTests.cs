// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.CrearFirma;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 unit de <see cref="LineasDeApariencia.Componer"/>: "Firmado digitalmente" solo aparece cuando hay un dato
/// que añadir a la firma; sin datos, la lista va vacía.
/// </summary>
public sealed class LineasDeAparienciaTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 10, 18, 24, 0, TimeSpan.Zero);

    private static IReadOnlyList<string> Componer(
        bool nombre = false, string? titular = "María Pérez Díaz", bool fecha = false,
        bool motivo = false, string motivoTexto = "", bool lugar = false, string lugarTexto = "") =>
        LineasDeApariencia.Componer(nombre, titular, fecha, Ahora, motivo, motivoTexto, lugar, lugarTexto);

    [Fact]
    public void Sin_nada_marcado_no_hay_lineas_ni_Firmado_digitalmente()
    {
        Assert.Empty(Componer());
    }

    [Fact]
    public void Marcado_pero_sin_dato_no_añade_nada()
    {
        Assert.Empty(Componer(nombre: true, titular: string.Empty));
        Assert.Empty(Componer(nombre: true, titular: null));
        Assert.Empty(Componer(motivo: true, motivoTexto: "   "));
        Assert.Empty(Componer(lugar: true, lugarTexto: " "));
    }

    [Fact]
    public void Con_el_nombre_hay_Firmado_digitalmente_y_el_nombre()
    {
        Assert.Equal(["Firmado digitalmente", "por María Pérez Díaz"], Componer(nombre: true));
    }

    [Fact]
    public void La_fecha_y_hora_sola_añade_Firmado_digitalmente_y_la_fecha()
    {
        Assert.Equal(["Firmado digitalmente", "10/11/2026 18:24"], Componer(fecha: true));
    }

    [Fact]
    public void El_motivo_y_el_lugar_con_texto_se_añaden_con_Firmado_digitalmente()
    {
        Assert.Equal(["Firmado digitalmente", "Motivo: Conforme"], Componer(motivo: true, motivoTexto: " Conforme "));
        Assert.Equal(["Firmado digitalmente", "La Habana"], Componer(lugar: true, lugarTexto: "La Habana"));
    }

    [Fact]
    public void Con_todo_marcado_salen_todas_las_lineas_en_su_orden()
    {
        Assert.Equal(
            ["Firmado digitalmente", "por María Pérez Díaz", "10/11/2026 18:24", "Motivo: Conforme", "La Habana"],
            Componer(nombre: true, fecha: true, motivo: true, motivoTexto: "Conforme", lugar: true, lugarTexto: "La Habana"));
    }
}
