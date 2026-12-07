// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Legal;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Los textos legales viven en docs/legal y el instalador de Windows los muestra desde textos-legales.rtf (generado con
/// generar-textos.py). Los dos tienen que ser de la versión que pide la app (<see cref="TextosLegales.Version"/>): si no,
/// el instalador anotaría como aceptada una versión distinta de la que se leyó.
/// </summary>
public sealed class TextosLegalesEnElRepositorioTests
{
    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Firmath.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró Firmath.slnx.");
    }

    [Theory]
    [InlineData("terminos.md", "Vigentes")]
    [InlineData("privacidad.md", "Vigente")]
    [InlineData("descargo.md", "Vigente")]
    public void Cada_texto_de_docs_legal_es_de_la_version_que_pide_la_app(string archivo, string vigente)
    {
        var texto = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "docs", "legal", archivo));

        Assert.Contains($"Versión {TextosLegales.Version} · {vigente} desde", texto, StringComparison.Ordinal);
    }

    /// <summary>
    /// #101: la versión 1.0 entró en vigor el 7 de diciembre de 2026, como publica firmath.cu
    /// (<c>LEGAL_EFFECTIVE_DATE</c> de firmath-landing). Ningún texto puede llevar ya el hueco de la fecha.
    /// </summary>
    [Theory]
    [InlineData("terminos.md", "Vigentes")]
    [InlineData("privacidad.md", "Vigente")]
    [InlineData("descargo.md", "Vigente")]
    public void Each_legal_text_states_its_effective_date(string archivo, string vigente)
    {
        var texto = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "docs", "legal", archivo));

        Assert.Contains($"Versión {TextosLegales.Version} · {vigente} desde el 7 de diciembre de 2026", texto, StringComparison.Ordinal);
        Assert.DoesNotContain("[FECHA DE PUBLICACI", texto, StringComparison.Ordinal);
    }

    [Fact]
    public void The_installer_RTF_has_no_pending_effective_date()
    {
        var rtf = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "tools", "instalador-windows", "textos-legales.rtf"));

        Assert.DoesNotContain("[FECHA", rtf, StringComparison.Ordinal);
        Assert.Equal(3, rtf.Split("desde el 7 de diciembre de 2026").Length - 1);
    }

    [Fact]
    public void El_RTF_del_instalador_lleva_los_tres_textos_de_esa_version()
    {
        var rtf = File.ReadAllText(Path.Combine(RaizDelRepositorio(), "tools", "instalador-windows", "textos-legales.rtf"));

        // En el RTF, «Versión 1.0» se escribe «Versi\u243?n 1.0».
        var veces = rtf.Split($"Versi\\u243?n {TextosLegales.Version} ").Length - 1;
        Assert.Equal(3, veces);
        Assert.Contains("T\\u233?rminos y condiciones de FIRMATH", rtf, StringComparison.Ordinal);
        Assert.Contains("Pol\\u237?tica de privacidad de FIRMATH", rtf, StringComparison.Ordinal);
        Assert.Contains("Descargo de responsabilidad de FIRMATH", rtf, StringComparison.Ordinal);
    }
}
