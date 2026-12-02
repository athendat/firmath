// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Mesa;

/// <summary>
/// Clasifica por su contenido un archivo que llega con Compartir → FIRMATH: muchas apps (WhatsApp, el
/// correo) lo envían como application/octet-stream y a veces sin extensión.
/// </summary>
internal static class ArchivoRecibido
{
    /// <summary>
    /// Si el archivo es un PKCS#12 (.p12/.pfx): una SEQUENCE cuyo primer elemento es la versión 3, en DER
    /// (<c>30 len 02 01 03</c>, longitud definida) o en BER con longitud indefinida (<c>30 80 02 01 03 … 00 00</c>).
    /// Todo lo demás sigue el camino de Abrir PDF, que ya sabe decir "PDF dañado".
    /// </summary>
    public static bool EsCertificado(string ruta)
    {
        Span<byte> cabecera = stackalloc byte[8];
        int leidos;
        try
        {
            using var flujo = File.OpenRead(ruta);
            leidos = flujo.ReadAtLeast(cabecera, cabecera.Length, throwOnEndOfStream: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        if (leidos < 5 || cabecera[0] != 0x30)
        {
            return false;
        }

        // Longitud: forma corta (< 0x80), larga DER (0x81..0x84 seguido de 1 a 4 bytes) o indefinida BER (0x80, el contenido
        // empieza enseguida). El resto de valores no son una longitud válida para un PKCS#12.
        var inicio = cabecera[1] switch
        {
            <= 0x80 => 2,
            >= 0x81 and <= 0x84 => 2 + (cabecera[1] & 0x7F),
            _ => -1,
        };
        return inicio > 0
            && inicio + 3 <= leidos
            && cabecera[inicio] == 0x02 && cabecera[inicio + 1] == 0x01 && cabecera[inicio + 2] == 0x03;
    }
}
