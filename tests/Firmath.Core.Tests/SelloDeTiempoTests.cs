// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.MiPdf;
using Firmath.Pruebas.Comun;

namespace Firmath.Core.Tests;

/// <summary>
/// S1 del sello de tiempo: FirmarDocumento pide el sello a una TSA local (BouncyCastle, sin red) detrás de
/// <see cref="ITimestampClient"/>, y VerificarDocumento lo lee con el motor y el CMS reales.
/// </summary>
public sealed class SelloDeTiempoTests : IDisposable
{
    private const string Direccion = "https://tsa.prueba.invalid/sellar";

    private static readonly DateTimeOffset Ahora = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    private readonly Entorno e = new();
    private readonly PkiDePrueba pki = new();
    private readonly RelojFijo reloj = new(Ahora);
    private readonly MiPdfEngine motor = new();
    private readonly TsaDePrueba tsaDePrueba;
    private readonly TsaSimulada tsa;

    public SelloDeTiempoTests()
    {
        tsaDePrueba = pki.Tsa();
        tsa = new TsaSimulada(tsaDePrueba);
    }

    public void Dispose()
    {
        e.Dispose();
        pki.Dispose();
    }

    private ResultadoDeFirma Firmar(bool anadirSello, string? direccion)
    {
        using var c = new LectorPkcs12().Leer(pki.Hoja(), CertificadosDePrueba.Contrasena).Certificado!;
        return new FirmarDocumento(motor, new FirmanteCmsCades(), new VerificadorDeCms(), tsa, reloj, new AlmacenDeColocacionEnMemoria(), new RevocacionDePrueba())
            .Ejecutar(new SolicitudDeFirma(e.Pdf(), e.Ruta("firmado.pdf"), c) { AnadirSelloDeTiempo = anadirSello, DireccionDelSello = direccion });
    }

    private FirmaVerificada Verificar(string ruta)
    {
        var verificar = new VerificarDocumento(motor, new VerificadorDeCms(), new AnclasDeConfianza([pki.Raiz]), new SinRevocar(), reloj);
        return Assert.Single(verificar.Ejecutar(ruta).Firmas);
    }

    [Fact]
    public void Con_el_sello_activado_y_una_direccion_la_firma_es_B_T_y_se_verifica_con_la_hora_garantizada()
    {
        tsaDePrueba.Hora = Ahora.AddMinutes(-3);

        var r = Firmar(anadirSello: true, Direccion);

        Assert.Null(r.Error);
        Assert.Equal(EstadoDelSello.Anadido, r.Sello);
        Assert.Equal([new Uri(Direccion)], tsa.Direcciones);
        var firma = Verificar(r.RutaDelFirmado!);
        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal(NivelDeFirma.PadesBT, firma.Nivel);
        Assert.True(firma.HoraConSello);
        Assert.Equal(Ahora.AddMinutes(-3), firma.Hora);
    }

    [Fact]
    public void Si_la_TSA_falla_firma_en_B_B_y_el_resultado_lo_indica()
    {
        tsaDePrueba.Fallar = true;

        var r = Firmar(anadirSello: true, Direccion);

        Assert.Null(r.Error);
        Assert.Equal(EstadoDelSello.Fallido, r.Sello);
        Assert.Equal(1, tsaDePrueba.Peticiones);
        var firma = Verificar(r.RutaDelFirmado!);
        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal(NivelDeFirma.PadesBB, firma.Nivel);
        Assert.False(firma.HoraConSello);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(true, "")]
    [InlineData(true, "   ")]
    [InlineData(false, Direccion)]
    public void Sin_direccion_o_con_el_sello_apagado_no_se_intenta_la_conexion(bool anadirSello, string? direccion)
    {
        var r = Firmar(anadirSello, direccion);

        Assert.Null(r.Error);
        Assert.Equal(EstadoDelSello.NoPedido, r.Sello);
        Assert.Empty(tsa.Direcciones);
        Assert.Equal(0, tsaDePrueba.Peticiones);
        Assert.Equal(NivelDeFirma.PadesBB, Verificar(r.RutaDelFirmado!).Nivel);
    }

    [Fact]
    public void Una_direccion_que_no_es_HTTP_no_se_conecta_y_firma_en_B_B_con_la_indicacion()
    {
        var r = Firmar(anadirSello: true, "no es una dirección");

        Assert.Null(r.Error);
        Assert.Equal(EstadoDelSello.Fallido, r.Sello);
        Assert.Empty(tsa.Direcciones);
    }

    /// <summary>El puerto con la TSA local detrás; anota a qué dirección se habría conectado.</summary>
    private sealed class TsaSimulada(TsaDePrueba tsa) : ITimestampClient
    {
        public List<Uri> Direcciones { get; } = [];

        public byte[] Sellar(Uri direccion, byte[] huella, AlgoritmoHash hash)
        {
            Direcciones.Add(direccion);
            return tsa.Sellar(huella, hash switch
            {
                AlgoritmoHash.Sha384 => HashAlgorithmName.SHA384,
                AlgoritmoHash.Sha512 => HashAlgorithmName.SHA512,
                _ => HashAlgorithmName.SHA256,
            });
        }
    }

    private sealed class SinRevocar : IRevocationChecker
    {
        public EstadoDeRevocacion Consultar(
            System.Security.Cryptography.X509Certificates.X509Certificate2 certificado,
            IReadOnlyList<System.Security.Cryptography.X509Certificates.X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida)
            => EstadoDeRevocacion.NoRevocado;
    }
}
