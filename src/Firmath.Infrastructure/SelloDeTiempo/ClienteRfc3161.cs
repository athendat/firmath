// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

using Firmath.Core.Firma;
using Firmath.Core.Pdf;

namespace Firmath.Infrastructure.SelloDeTiempo;

/// <summary>
/// Cliente RFC 3161 por HTTP con .NET (<see cref="Rfc3161TimestampRequest"/>): envía solo la huella con un nonce y
/// comprueba que la respuesta corresponde a la petición y que el token está bien firmado. No tiene dirección por defecto.
/// </summary>
/// <remarks>
/// El puerto es síncrono porque lo llama el motor PDF desde su callback de sello. Los casos de uso se ejecutan fuera del
/// hilo de interfaz, así que esperar aquí no bloquea la pantalla.
/// </remarks>
public sealed class ClienteRfc3161(HttpClient http) : ITimestampClient
{
    public byte[] Sellar(Uri direccion, byte[] huella, AlgoritmoHash hash)
    {
        ArgumentNullException.ThrowIfNull(direccion);
        ArgumentNullException.ThrowIfNull(huella);
        var nombre = hash switch
        {
            AlgoritmoHash.Sha384 => HashAlgorithmName.SHA384,
            AlgoritmoHash.Sha512 => HashAlgorithmName.SHA512,
            _ => HashAlgorithmName.SHA256,
        };
        var peticion = Rfc3161TimestampRequest.CreateFromHash(huella, nombre, requestSignerCertificates: true, nonce: Nonce());

        using var contenido = new ByteArrayContent(peticion.Encode());
        contenido.Headers.ContentType = new MediaTypeHeaderValue("application/timestamp-query");
        using var mensaje = new HttpRequestMessage(HttpMethod.Post, direccion) { Content = contenido };
        using var respuesta = http.SendAsync(mensaje).ConfigureAwait(false).GetAwaiter().GetResult();
        respuesta.EnsureSuccessStatusCode();
        var bytes = respuesta.Content.ReadAsByteArrayAsync().ConfigureAwait(false).GetAwaiter().GetResult();

        // Comprueba el estado, la huella, el nonce y que se pidió el certificado.
        var token = peticion.ProcessResponse(bytes, out _);
        if (!token.VerifySignatureForHash(huella, nombre, out _))
            throw new CryptographicException("La firma del sello de tiempo no es correcta.");
        return token.AsSignedCms().Encode();
    }

    /// <summary>Nonce aleatorio de 64 bits, positivo (el primer byte sin el bit alto).</summary>
    private static byte[] Nonce()
    {
        var nonce = RandomNumberGenerator.GetBytes(8);
        nonce[0] &= 0x7F;
        nonce[0] |= 0x01;
        return nonce;
    }
}
