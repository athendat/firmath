// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Confirmar;

namespace Firmath.Presentation.Tests;

public sealed class PdfParaFirmarTests
{
    [Fact]
    public void Una_contrasena_vacia_se_normaliza_a_null()
    {
        Assert.Null(new PdfParaFirmar("a.pdf", string.Empty).ContrasenaPdf);
        Assert.Null(new PdfParaFirmar("a.pdf").ContrasenaPdf);
        Assert.Equal("clave", new PdfParaFirmar("a.pdf", "clave").ContrasenaPdf);
    }

    [Fact]
    public void Desde_acepta_un_PdfParaFirmar_tal_cual_y_una_ruta_suelta()
    {
        var pdf = new PdfParaFirmar("a.pdf", "clave");

        Assert.Same(pdf, PdfParaFirmar.Desde(pdf));
        Assert.Equal(new PdfParaFirmar("b.pdf"), PdfParaFirmar.Desde("b.pdf"));
    }

    [Fact]
    public void Desde_rechaza_cualquier_otro_parametro()
    {
        Assert.Throws<ArgumentException>(() => PdfParaFirmar.Desde(null));
        Assert.Throws<ArgumentException>(() => PdfParaFirmar.Desde(42));
    }
}
