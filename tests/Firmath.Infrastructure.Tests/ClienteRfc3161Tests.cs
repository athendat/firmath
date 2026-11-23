// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

using Firmath.Core.Pdf;
using Firmath.Infrastructure.SelloDeTiempo;
using Firmath.Pruebas.Comun;

namespace Firmath.Infrastructure.Tests;

/// <summary>
/// El cliente RFC 3161 contra una TSA local (BouncyCastle) servida por un <see cref="HttpMessageHandler"/> falso: sin red.
/// </summary>
public sealed class ClienteRfc3161Tests
{
    private static readonly Uri Direccion = new("https://tsa.prueba.invalid/sellar");

    private readonly TsaDePrueba tsa = new();

    [Theory]
    [InlineData(AlgoritmoHash.Sha256, "SHA256", 32)]
    [InlineData(AlgoritmoHash.Sha384, "SHA384", 48)]
    [InlineData(AlgoritmoHash.Sha512, "SHA512", 64)]
    public void Envia_solo_la_huella_por_POST_y_devuelve_un_token_integro_sobre_ella(AlgoritmoHash hash, string nombre, int largo)
    {
        var huella = RandomNumberGenerator.GetBytes(largo);
        var http = new HttpFalso(peticion => tsa.Responder(peticion));

        var tokenDer = new ClienteRfc3161(new HttpClient(http)).Sellar(Direccion, huella, hash);

        Assert.Equal(Direccion, http.Uri);
        Assert.Equal(HttpMethod.Post, http.Metodo);
        Assert.Equal("application/timestamp-query", http.TipoDeContenido);
        Assert.True(Rfc3161TimestampRequest.TryDecode(http.Cuerpo!, out var peticion, out _));
        Assert.Equal(huella, peticion!.GetMessageHash().ToArray());
        Assert.True(Rfc3161TimestampToken.TryDecode(tokenDer, out var token, out _));
        Assert.True(token!.VerifySignatureForHash(huella, new HashAlgorithmName(nombre), out _));
    }

    [Fact]
    public void Si_la_TSA_responde_con_un_error_HTTP_lanza()
    {
        var http = new HttpFalso(_ => [], HttpStatusCode.InternalServerError);

        Assert.ThrowsAny<Exception>(() => new ClienteRfc3161(new HttpClient(http)).Sellar(Direccion, new byte[32], AlgoritmoHash.Sha256));
    }

    [Fact]
    public void Sin_red_lanza()
    {
        tsa.Fallar = true;
        var http = new HttpFalso(peticion => tsa.Responder(peticion));

        Assert.Throws<HttpRequestException>(() => new ClienteRfc3161(new HttpClient(http)).Sellar(Direccion, new byte[32], AlgoritmoHash.Sha256));
    }

    [Fact]
    public void Si_la_respuesta_no_corresponde_a_la_peticion_lanza()
    {
        // La TSA responde a otra petición (otra huella y otro nonce).
        var otra = Rfc3161TimestampRequest.CreateFromHash(new byte[32], HashAlgorithmName.SHA256, requestSignerCertificates: true).Encode();
        var http = new HttpFalso(_ => tsa.Responder(otra));

        Assert.ThrowsAny<CryptographicException>(() =>
            new ClienteRfc3161(new HttpClient(http)).Sellar(Direccion, RandomNumberGenerator.GetBytes(32), AlgoritmoHash.Sha256));
    }

    [Fact]
    public void Si_la_TSA_rechaza_la_peticion_lanza()
    {
        var http = new HttpFalso(_ => Convert.FromHexString("3003020102")); // TimeStampResp { status = rejection }

        Assert.ThrowsAny<CryptographicException>(() =>
            new ClienteRfc3161(new HttpClient(http)).Sellar(Direccion, new byte[32], AlgoritmoHash.Sha256));
    }

    private sealed class HttpFalso(Func<byte[], byte[]> responder, HttpStatusCode estado = HttpStatusCode.OK) : HttpMessageHandler
    {
        public Uri? Uri { get; private set; }

        public HttpMethod? Metodo { get; private set; }

        public string? TipoDeContenido { get; private set; }

        public byte[]? Cuerpo { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Uri = request.RequestUri;
            Metodo = request.Method;
            TipoDeContenido = request.Content?.Headers.ContentType?.MediaType;
            Cuerpo = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            var respuesta = new ByteArrayContent(responder(Cuerpo ?? []));
            respuesta.Headers.ContentType = new("application/timestamp-reply");
            return new HttpResponseMessage(estado) { Content = respuesta };
        }
    }
}
