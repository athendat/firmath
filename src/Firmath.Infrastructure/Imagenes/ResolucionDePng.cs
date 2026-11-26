// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Buffers.Binary;

namespace Firmath.Infrastructure.Imagenes;

/// <summary>Escribe la resolución (chunk pHYs) en un PNG, sin tocar los píxeles.</summary>
public static class ResolucionDePng
{
    private static readonly byte[] Firma = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Devuelve el PNG con la resolución indicada, en píxeles por pulgada (ppp).</summary>
    public static byte[] Fijar(byte[] png, int ppp)
    {
        ArgumentNullException.ThrowIfNull(png);
        if (!png.AsSpan().StartsWith(Firma))
        {
            throw new ArgumentException("No es un PNG.", nameof(png));
        }

        using var salida = new MemoryStream(png.Length + 21);
        salida.Write(png, 0, Firma.Length);

        var escrito = false;
        var pos = Firma.Length;
        while (pos + 12 <= png.Length)
        {
            var longitud = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos));
            var tipo = png.AsSpan(pos + 4, 4);
            var total = 12 + longitud;
            if (!tipo.SequenceEqual("pHYs"u8))
            {
                salida.Write(png, pos, total);
            }

            // Va después de IHDR y antes de los datos.
            if (!escrito && tipo.SequenceEqual("IHDR"u8))
            {
                EscribirPhys(salida, ppp);
                escrito = true;
            }

            pos += total;
        }

        return salida.ToArray();
    }

    private static void EscribirPhys(Stream salida, int ppp)
    {
        // 1 pulgada = 0,0254 m.
        var porMetro = (uint)Math.Round(ppp / 0.0254);
        Span<byte> chunk = stackalloc byte[21];
        BinaryPrimitives.WriteUInt32BigEndian(chunk, 9);
        "pHYs"u8.CopyTo(chunk[4..]);
        BinaryPrimitives.WriteUInt32BigEndian(chunk[8..], porMetro);
        BinaryPrimitives.WriteUInt32BigEndian(chunk[12..], porMetro);
        chunk[16] = 1;
        BinaryPrimitives.WriteUInt32BigEndian(chunk[17..], Crc32(chunk.Slice(4, 13)));
        salida.Write(chunk);
    }

    // CRC-32 de PNG (polinomio 0xEDB88320).
    private static uint Crc32(ReadOnlySpan<byte> datos)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in datos)
        {
            crc ^= b;
            for (var i = 0; i < 8; i++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }
}
