// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text;

using Firmath.Core.Pdf;

namespace Firmath.Core.Tests;

public sealed class BytesFirmadosTests
{
    // "AAAA" + "<" + hueco + ">" + "BBBB": a = 0, b = 4 (el «<» está en 4), c = 5 + hueco + 1, d = 4.
    private static (FirmaPdfLeida Firma, byte[] Pdf) Con(string hueco)
    {
        var pdf = Encoding.Latin1.GetBytes($"AAAA<{hueco}>BBBB");
        long c = 4 + 1 + hueco.Length + 1;
        return (new FirmaPdfLeida([0, 4, c, 4], [], FirmaPdfLeida.SubFilterPades), pdf);
    }

    [Theory]
    [InlineData("0A1b2C")]
    [InlineData("0A 1b\r\n2C\t00")]
    public void Un_hueco_de_digitos_hexadecimales_con_espacios_es_una_firma(string hueco)
    {
        var (firma, pdf) = Con(hueco);

        Assert.Equal("AAAABBBB", Encoding.Latin1.GetString(firma.BytesFirmados(pdf)!));
    }

    [Theory]
    [InlineData("0A1Z2C")]
    [InlineData("0A>1b<2C")]
    [InlineData("0A/Page1b")]
    public void Un_hueco_con_algo_que_no_es_hexadecimal_no_tiene_la_forma_de_una_firma(string hueco)
    {
        var (firma, pdf) = Con(hueco);

        Assert.Null(firma.BytesFirmados(pdf));
    }
}
