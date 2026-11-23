// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;

namespace Firmath.Core.Tests;

/// <summary>Historia 57: el primer duplicado de un firmado se llama «(2)», en Windows y en Android.</summary>
public sealed class NombreSinRepetirTests
{
    [Fact]
    public void Si_el_nombre_esta_libre_se_usa_tal_cual()
    {
        Assert.Equal("Contrato_firmado.pdf", NombresDeFirmado.SinRepetir("Contrato_firmado.pdf", _ => false));
    }

    [Fact]
    public void El_primer_duplicado_se_llama_con_un_2()
    {
        var existentes = new HashSet<string> { "Contrato_firmado.pdf" };

        Assert.Equal("Contrato_firmado (2).pdf", NombresDeFirmado.SinRepetir("Contrato_firmado.pdf", existentes.Contains));
    }

    [Fact]
    public void Los_siguientes_duplicados_siguen_la_numeracion()
    {
        var existentes = new HashSet<string> { "Acta.pdf", "Acta (2).pdf", "Acta (3).pdf" };

        Assert.Equal("Acta (4).pdf", NombresDeFirmado.SinRepetir("Acta.pdf", existentes.Contains));
    }

    [Fact]
    public void Un_nombre_sin_extension_tambien_se_numera()
    {
        var existentes = new HashSet<string> { "Acta" };

        Assert.Equal("Acta (2)", NombresDeFirmado.SinRepetir("Acta", existentes.Contains));
    }
}
