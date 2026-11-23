// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Net;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Revocacion;
using Firmath.Pruebas.Comun;

namespace Firmath.Infrastructure.Tests;

/// <summary>
/// OCSP y CRL con respuestas generadas en local por la PKI de prueba (BouncyCastle y .NET), servidas por un
/// <see cref="HttpMessageHandler"/> falso: sin red.
/// </summary>
public sealed class RevocacionEnLineaTests : IDisposable
{
    private const string UrlOcsp = "http://ocsp.prueba.invalid/";
    private const string UrlCrl = "http://crl.prueba.invalid/intermedio.crl";

    private readonly PkiDePrueba pki = new();
    private readonly X509Certificate2 hoja;
    private readonly ServiciosFalsos servicios = new();

    public RevocacionEnLineaTests() => hoja = CertificadosDePrueba.Cargar(pki.Hoja(urlOcsp: UrlOcsp, urlCrl: UrlCrl));

    public void Dispose()
    {
        hoja.Dispose();
        pki.Dispose();
    }

    private EstadoDeRevocacion Consultar(X509Certificate2? certificado = null, bool permitida = true, DateTimeOffset? aFecha = null) =>
        new RevocacionEnLinea(new HttpClient(servicios))
            .Consultar(certificado ?? hoja, [certificado ?? hoja, pki.Intermedio, pki.Raiz], aFecha ?? DateTimeOffset.UtcNow, permitida);

    [Fact]
    public void Con_OCSP_bueno_no_esta_revocado_y_no_se_consulta_la_CRL()
    {
        servicios.Ocsp = p => pki.RespuestaOcsp(p, EstadoOcsp.Bueno);

        Assert.Equal(EstadoDeRevocacion.NoRevocado, Consultar());
        Assert.Equal(["POST " + UrlOcsp + " application/ocsp-request"], servicios.Peticiones);
    }

    [Fact]
    public void Con_OCSP_revocado_esta_revocado()
    {
        servicios.Ocsp = p => pki.RespuestaOcsp(p, EstadoOcsp.Revocado);

        Assert.Equal(EstadoDeRevocacion.Revocado, Consultar());
    }

    [Theory]
    [InlineData("caido")]
    [InlineData("desconocido")]
    [InlineData("firma ajena")]
    [InlineData("caducada")]
    public void Si_el_OCSP_falla_o_no_es_fiable_se_consulta_la_CRL(string caso)
    {
        servicios.Ocsp = caso switch
        {
            "caido" => _ => throw new HttpRequestException("sin conexión"),
            "desconocido" => p => pki.RespuestaOcsp(p, EstadoOcsp.Desconocido),
            "firma ajena" => p => pki.RespuestaOcsp(p, EstadoOcsp.Bueno, firmaAjena: true),
            _ => p => pki.RespuestaOcsp(p, EstadoOcsp.Bueno, DateTimeOffset.UtcNow.AddDays(-10), DateTimeOffset.UtcNow.AddDays(-3)),
        };
        servicios.Crl = () => pki.Crl([hoja]);

        Assert.Equal(EstadoDeRevocacion.Revocado, Consultar());
        Assert.Equal("GET " + UrlCrl, servicios.Peticiones[^1]);
    }

    [Fact]
    public void Si_la_CRL_no_lo_lista_no_esta_revocado()
    {
        servicios.Ocsp = _ => throw new HttpRequestException("sin conexión");
        using var otro = CertificadosDePrueba.Cargar(pki.Hoja(sujeto: "CN=Otro titular, O=Pruebas FIRMATH, C=CU"));
        servicios.Crl = () => pki.Crl([otro]);

        Assert.Equal(EstadoDeRevocacion.NoRevocado, Consultar());
    }

    [Theory]
    [InlineData("caducada")]
    [InlineData("firma ajena")]
    public void Una_CRL_caducada_o_falsificada_no_sirve_y_queda_no_comprobado(string caso)
    {
        servicios.Ocsp = _ => throw new HttpRequestException("sin conexión");
        servicios.Crl = caso == "caducada"
            ? () => pki.Crl([], siguiente: DateTimeOffset.UtcNow.AddDays(-1))
            : () => pki.Crl([], firmaAjena: true);

        Assert.Equal(EstadoDeRevocacion.NoComprobado, Consultar());
    }

    [Fact]
    public void Sin_red_queda_no_comprobado()
    {
        servicios.Ocsp = _ => throw new HttpRequestException("sin conexión");
        servicios.Crl = () => throw new HttpRequestException("sin conexión");

        Assert.Equal(EstadoDeRevocacion.NoComprobado, Consultar());
        Assert.Equal(2, servicios.Peticiones.Count);
    }

    [Fact]
    public void Con_un_error_HTTP_queda_no_comprobado()
    {
        servicios.Estado = HttpStatusCode.ServiceUnavailable;
        servicios.Ocsp = p => pki.RespuestaOcsp(p, EstadoOcsp.Bueno);
        servicios.Crl = () => pki.Crl([]);

        Assert.Equal(EstadoDeRevocacion.NoComprobado, Consultar());
    }

    [Fact]
    public void Con_el_ajuste_apagado_no_se_abre_ninguna_conexion()
    {
        servicios.Ocsp = p => pki.RespuestaOcsp(p, EstadoOcsp.Bueno);

        Assert.Equal(EstadoDeRevocacion.NoComprobado, Consultar(permitida: false));
        Assert.Empty(servicios.Peticiones);
    }

    [Fact]
    public void Un_certificado_sin_direcciones_de_revocacion_queda_no_comprobado()
    {
        using var sinDirecciones = CertificadosDePrueba.Cargar(pki.Hoja());

        Assert.Equal(EstadoDeRevocacion.NoComprobado, Consultar(sinDirecciones));
        Assert.Empty(servicios.Peticiones);
    }

    [Fact]
    public void La_respuesta_se_juzga_a_la_fecha_pedida()
    {
        servicios.Ocsp = p => pki.RespuestaOcsp(p, EstadoOcsp.Bueno);
        servicios.Crl = () => pki.Crl([]);

        Assert.Equal(EstadoDeRevocacion.NoComprobado, Consultar(aFecha: DateTimeOffset.UtcNow.AddDays(5)));
    }

    /// <summary>El OCSP y la CRL de la PKI de prueba detrás de un handler HTTP; anota cada petición.</summary>
    private sealed class ServiciosFalsos : HttpMessageHandler
    {
        public Func<byte[], byte[]> Ocsp { get; set; } = _ => throw new HttpRequestException("sin OCSP");

        public Func<byte[]> Crl { get; set; } = () => throw new HttpRequestException("sin CRL");

        public HttpStatusCode Estado { get; set; } = HttpStatusCode.OK;

        public List<string> Peticiones { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.AbsoluteUri;
            Peticiones.Add($"{request.Method} {url}{(request.Content?.Headers.ContentType is { } t ? " " + t.MediaType : "")}");
            byte[] cuerpo = url == UrlOcsp
                ? Ocsp(await request.Content!.ReadAsByteArrayAsync(cancellationToken))
                : url == UrlCrl ? Crl() : throw new HttpRequestException("dirección desconocida");
            return new HttpResponseMessage(Estado) { Content = new ByteArrayContent(cuerpo) };
        }
    }
}
