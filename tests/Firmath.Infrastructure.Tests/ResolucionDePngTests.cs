// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Infrastructure.Imagenes;
using Firmath.Pruebas.Comun;

namespace Firmath.Infrastructure.Tests;

public sealed class ResolucionDePngTests
{
    private static (uint X, uint Y, byte Unidad)? LeerPhys(byte[] png)
    {
        var pos = 8;
        while (pos + 12 <= png.Length)
        {
            var longitud = (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos));
            var tipo = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            if (tipo == "pHYs")
            {
                var datos = png.AsSpan(pos + 8, 9);
                return (System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(datos), System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(datos[4..]), datos[8]);
            }

            pos += 12 + longitud;
        }

        return null;
    }

    [Fact]
    public void A_300_ppp_se_escribe_pHYs_con_11811_pixeles_por_metro()
    {
        var original = Entorno.Png();
        Assert.Null(LeerPhys(original));

        var resultado = ResolucionDePng.Fijar(original, 300);

        Assert.Equal((11811u, 11811u, (byte)1), LeerPhys(resultado));
        Assert.StartsWith("\u0089PNG", System.Text.Encoding.Latin1.GetString(resultado, 0, 4));
    }

    [Fact]
    public void Fijar_dos_veces_deja_un_solo_pHYs_y_el_ultimo_valor()
    {
        var resultado = ResolucionDePng.Fijar(ResolucionDePng.Fijar(Entorno.Png(), 72), 300);

        Assert.Equal((11811u, 11811u, (byte)1), LeerPhys(resultado));
        var cuenta = 0;
        for (var i = 0; i + 4 <= resultado.Length; i++)
        {
            if (resultado.AsSpan(i, 4).SequenceEqual("pHYs"u8))
            {
                cuenta++;
            }
        }

        Assert.Equal(1, cuenta);
    }

    [Fact]
    public void El_CRC_del_chunk_pHYs_es_el_de_PNG()
    {
        // pHYs a 300 ppp: tipo + datos. El CRC esperado se calculó aparte con zlib.crc32 de Node.
        var resultado = ResolucionDePng.Fijar(Entorno.Png(), 300);
        var pos = Array.FindIndex(resultado, 8, i => i == (byte)'p');
        while (!resultado.AsSpan(pos, 4).SequenceEqual("pHYs"u8))
        {
            pos = Array.FindIndex(resultado, pos + 1, i => i == (byte)'p');
        }

        var crc = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(resultado.AsSpan(pos + 13));
        Assert.Equal(0x78A53F76u, crc);
    }

    [Fact]
    public void Lo_que_no_es_un_PNG_se_rechaza()
    {
        Assert.Throws<ArgumentException>(() => ResolucionDePng.Fijar([1, 2, 3], 300));
    }
}
