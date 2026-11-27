// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography.X509Certificates;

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
/// S1 de VerificarDocumento: motor, CMS y cadena reales con una PKI de prueba (raíz, intermedio y hoja) cuyas anclas se
/// inyectan. Solo se simulan el reloj y la revocación.
/// </summary>
public sealed class VerificarDocumentoTests : IDisposable
{
    /// <summary>La hora actual al segundo (la precisión de /M).</summary>
    private static readonly DateTimeOffset Ahora = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    private readonly Entorno e = new();
    private readonly PkiDePrueba pki = new();
    private readonly RelojFijo reloj = new(Ahora);
    private readonly RevocacionSimulada revocacion = new() { Estado = EstadoDeRevocacion.NoRevocado };
    private readonly MiPdfEngine motor = new();
    private readonly FirmanteCmsCades firmanteCms = new();
    private AnclasDeConfianza anclas;

    public VerificarDocumentoTests() => anclas = new AnclasDeConfianza([pki.Raiz]);

    public void Dispose()
    {
        e.Dispose();
        pki.Dispose();
    }

    private VerificarDocumento CasoDeUso() => new(motor, new VerificadorDeCms(), anclas, revocacion, reloj);

    private static CertificadoAbierto Abrir(byte[] p12) => new LectorPkcs12().Leer(p12, CertificadosDePrueba.Contrasena).Certificado!;

    /// <summary>Firma con FIRMATH (FirmarDocumento) una hoja vigente de la PKI de prueba.</summary>
    private string Firmado(string? origen = null, string nombre = "firmado.pdf", byte[]? p12 = null, string? contrasenaPdf = null)
    {
        using var c = Abrir(p12 ?? pki.Hoja());
        var r = new FirmarDocumento(motor, firmanteCms, new VerificadorDeCms(), new TsaQueNoSeUsa(), reloj, new AlmacenDeColocacionEnMemoria(), new RevocacionDePrueba())
            .Ejecutar(new SolicitudDeFirma(origen ?? e.Pdf(), e.Ruta(nombre), c) { ContrasenaPdf = contrasenaPdf });
        Assert.Null(r.Error);
        return r.RutaDelFirmado!;
    }

    /// <summary>Firma directamente con el motor, sin las reglas de FirmarDocumento (para certificados que FIRMATH no admite).</summary>
    /// <param name="huellaAjena">El sello se pide sobre otra huella: un token íntegro que no corresponde a esta firma.</param>
    private string FirmadoPorElMotor(byte[] p12, DateTimeOffset horaDeclarada, TsaDePrueba? tsa = null, string nombre = "motor.pdf", bool huellaAjena = false)
    {
        using var c = Abrir(p12);
        var destino = e.Ruta(nombre);
        var hash = ReglasDeCertificado.HashSegunClave(c.Certificado);
        motor.Firmar(new PeticionDeFirmaPdf(e.Pdf(), destino, hash, datos => firmanteCms.Firmar(datos, c, hash))
        {
            CertificadoFirmante = c.Certificado.RawData,
            HoraDeclarada = horaDeclarada,
            SellarTiempo = tsa is null ? null : (huella, h) => tsa.Sellar(huellaAjena ? new byte[huella.Length] : huella, Nombre(h)),
        });
        return destino;
    }

    private static System.Security.Cryptography.HashAlgorithmName Nombre(AlgoritmoHash h) => h switch
    {
        AlgoritmoHash.Sha384 => System.Security.Cryptography.HashAlgorithmName.SHA384,
        AlgoritmoHash.Sha512 => System.Security.Cryptography.HashAlgorithmName.SHA512,
        _ => System.Security.Cryptography.HashAlgorithmName.SHA256,
    };

    private FirmaVerificada Unica(string ruta, string? contrasenaPdf = null, bool comprobarEnLinea = true)
    {
        var r = CasoDeUso().Ejecutar(ruta, contrasenaPdf, comprobarEnLinea);
        Assert.Null(r.Error);
        return Assert.Single(r.Firmas);
    }

    [Fact]
    public void Una_firma_de_FIRMATH_integra_de_la_PKI_incluida_y_no_revocada_es_Valida_con_sus_detalles()
    {
        var firma = Unica(Firmado());

        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal(MotivoDelEstado.Ninguno, firma.Motivo);
        Assert.Equal(1, firma.Numero);
        Assert.Equal(0, firma.Pagina);
        Assert.Equal(NivelDeFirma.PadesBB, firma.Nivel);
        Assert.Equal("Titular de prueba", firma.Firmante!.Titular);
        Assert.StartsWith("AC intermedia de prueba", firma.Firmante.Emisor, StringComparison.Ordinal);
        Assert.False(string.IsNullOrEmpty(firma.Firmante.NumeroSerie));
        Assert.Equal(AlgoritmoHash.Sha256, firma.Hash);
        Assert.Equal(32, firma.Huella!.Length);
        Assert.Equal(Ahora, firma.Hora);
        Assert.False(firma.HoraConSello);
        Assert.True(firma.CubreTodoElDocumento);
    }

    [Fact]
    public void Si_la_revocacion_no_se_pudo_consultar_es_No_comprobada()
    {
        revocacion.Estado = EstadoDeRevocacion.NoComprobado;

        var firma = Unica(Firmado());

        Assert.Equal(EstadoDeFirma.NoComprobada, firma.Estado);
        Assert.Equal(MotivoDelEstado.RevocacionNoComprobada, firma.Motivo);
    }

    [Fact]
    public void Un_certificado_revocado_es_No_valido()
    {
        revocacion.Estado = EstadoDeRevocacion.Revocado;

        var firma = Unica(Firmado());

        Assert.Equal(EstadoDeFirma.NoValida, firma.Estado);
        Assert.Equal(MotivoDelEstado.CertificadoRevocado, firma.Motivo);
    }

    [Fact]
    public void Un_certificado_revocado_es_No_valido_aunque_la_hora_declarada_sea_antigua_porque_se_consulta_a_fecha_de_hoy()
    {
        revocacion.Estado = EstadoDeRevocacion.Revocado;
        var p12 = pki.Hoja(desde: Ahora.AddYears(-2), hasta: Ahora.AddDays(-1));
        reloj.Ahora = Ahora.AddDays(30);

        var firma = Unica(FirmadoPorElMotor(p12, Ahora.AddDays(-200)));

        Assert.Equal(EstadoDeFirma.NoValida, firma.Estado);
        Assert.Equal(MotivoDelEstado.CertificadoRevocado, firma.Motivo);
        Assert.Equal(Ahora.AddDays(30), revocacion.AFecha);
    }

    [Fact]
    public void Con_el_ajuste_de_comprobar_en_linea_apagado_la_revocacion_no_se_permite_y_es_No_comprobada()
    {
        var firma = Unica(Firmado(), comprobarEnLinea: false);

        Assert.Equal(EstadoDeFirma.NoComprobada, firma.Estado);
        Assert.Equal(MotivoDelEstado.RevocacionNoComprobada, firma.Motivo);
        Assert.False(revocacion.Permitida);
    }

    [Fact]
    public void Con_el_ajuste_encendido_la_revocacion_se_consulta_para_el_firmante_con_su_cadena()
    {
        var firma = Unica(Firmado());

        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.True(revocacion.Permitida);
        Assert.Equal("CN=Titular de prueba, O=Pruebas FIRMATH, C=CU", revocacion.Consultado!.Subject);
        Assert.Equal([pki.Intermedio.Thumbprint, pki.Raiz.Thumbprint], revocacion.Cadena!.Skip(1).Select(c => c.Thumbprint));
    }

    [Fact]
    public void Una_raiz_desconocida_es_No_comprobada_aunque_la_firma_este_integra()
    {
        using var otra = new PkiDePrueba("Otra");
        anclas = new AnclasDeConfianza([otra.Raiz]);

        var firma = Unica(Firmado());

        Assert.Equal(EstadoDeFirma.NoComprobada, firma.Estado);
        Assert.Equal(MotivoDelEstado.AutoridadDesconocida, firma.Motivo);
        Assert.Null(revocacion.Consultado);
    }

    [Fact]
    public void Un_certificado_autofirmado_no_es_de_una_autoridad_incluida_y_queda_No_comprobado()
    {
        var firma = Unica(Firmado(p12: CertificadosDePrueba.Pkcs12()));

        Assert.Equal(EstadoDeFirma.NoComprobada, firma.Estado);
        Assert.Equal(MotivoDelEstado.AutoridadDesconocida, firma.Motivo);
    }

    [Fact]
    public void El_intermedio_que_no_viene_en_la_firma_se_toma_de_los_certificados_de_confianza()
    {
        anclas = new AnclasDeConfianza([pki.Raiz, pki.Intermedio]);

        var firma = Unica(Firmado(p12: pki.Hoja(conIntermedio: false)));

        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal([pki.Raiz.Thumbprint], anclas.Anclas.Select(a => a.Thumbprint));
        Assert.Equal([pki.Intermedio.Thumbprint], anclas.Intermedios.Select(a => a.Thumbprint));
    }

    [Fact]
    public void Un_intermedio_de_confianza_no_es_un_ancla()
    {
        anclas = new AnclasDeConfianza([pki.Intermedio]);

        var firma = Unica(Firmado());

        Assert.Equal(EstadoDeFirma.NoComprobada, firma.Estado);
        Assert.Equal(MotivoDelEstado.AutoridadDesconocida, firma.Motivo);
    }

    [Fact]
    public void Cambiar_los_metadatos_despues_de_firmar_es_Documento_modificado()
    {
        var firmado = Firmado();
        var cambiado = e.Ruta("metadatos.pdf");
        File.WriteAllBytes(cambiado, Entorno.AnadirRevisionDeMetadatos(File.ReadAllBytes(firmado)));

        var firma = Unica(cambiado);

        Assert.Equal(EstadoDeFirma.DocumentoModificado, firma.Estado);
        Assert.Equal(MotivoDelEstado.CambiosPosteriores, firma.Motivo);
        Assert.False(firma.CubreTodoElDocumento);
    }

    [Fact]
    public void Un_byte_cambiado_dentro_de_lo_firmado_es_Documento_modificado()
    {
        var bytes = File.ReadAllBytes(Firmado());
        bytes[System.Text.Encoding.Latin1.GetString(bytes).IndexOf(Entorno.Marcador, StringComparison.Ordinal)] = (byte)'X';
        var manipulado = e.Ruta("manipulado.pdf");
        File.WriteAllBytes(manipulado, bytes);

        var firma = Unica(manipulado);

        Assert.Equal(EstadoDeFirma.DocumentoModificado, firma.Estado);
        Assert.Equal(MotivoDelEstado.NoIntegra, firma.Motivo);
    }

    [Fact]
    public void Un_DSS_despues_de_firmar_esta_permitido_pero_no_tapa_un_cambio_anterior()
    {
        var firmado = Firmado();
        var soloDss = e.Ruta("solo-dss.pdf");
        Fixtures.AnadirDss(firmado, soloDss);
        var cambio = e.Ruta("cambio.pdf");
        Fixtures.CambiarContenidoDePagina(firmado, cambio);
        var cambioYDss = e.Ruta("cambio-dss.pdf");
        Fixtures.AnadirDss(cambio, cambioYDss);

        Assert.Equal(EstadoDeFirma.Valida, Unica(soloDss).Estado);
        var tapada = Unica(cambioYDss);
        Assert.Equal(EstadoDeFirma.DocumentoModificado, tapada.Estado);
        Assert.Equal(MotivoDelEstado.CambiosPosteriores, tapada.Motivo);
    }

    [Fact]
    public void Una_segunda_firma_no_modifica_la_primera()
    {
        var uno = Firmado(nombre: "uno.pdf");
        var dos = Firmado(uno, "dos.pdf", pki.Hoja(TipoClave.P384, "CN=Segunda Persona, O=Pruebas FIRMATH, C=CU"));

        var r = CasoDeUso().Ejecutar(dos);

        Assert.Equal([1, 2], r.Firmas.Select(f => f.Numero));
        Assert.All(r.Firmas, f => Assert.Equal(EstadoDeFirma.Valida, f.Estado));
        Assert.Equal([false, true], r.Firmas.Select(f => f.CubreTodoElDocumento));
        Assert.Equal([AlgoritmoHash.Sha256, AlgoritmoHash.Sha384], r.Firmas.Select(f => f.Hash));
    }

    [Fact]
    public void Una_segunda_firma_visible_sobre_un_PDF_etiquetado_no_cambia_el_estado_de_la_primera()
    {
        var uno = Firmado(e.PdfEtiquetado(), "etiquetado-uno.pdf");
        var antes = Unica(uno);
        using var c2 = Abrir(pki.Hoja(TipoClave.P384, "CN=Segunda Persona, O=Pruebas FIRMATH, C=CU"));
        var dos = e.Ruta("etiquetado-dos.pdf");
        var r = new FirmarDocumento(motor, firmanteCms, new VerificadorDeCms(), new TsaQueNoSeUsa(), reloj, new AlmacenDeColocacionEnMemoria(), new RevocacionDePrueba())
            .Ejecutar(new SolicitudDeFirma(uno, dos, c2)
            {
                Colocacion = new Colocacion(1, CajaPdf.DesdeTamano(320, 600, 200, 70)),
                AparienciaPng = Entorno.Png(),
            });
        Assert.Null(r.Error);

        var despues = CasoDeUso().Ejecutar(dos);

        Assert.Null(despues.Error);
        Assert.Equal([1, 2], despues.Firmas.Select(f => f.Numero));
        Assert.Equal(EstadoDeFirma.Valida, antes.Estado);
        Assert.Equal(antes.Estado, despues.Firmas[0].Estado);
        Assert.Equal(antes.Motivo, despues.Firmas[0].Motivo);
        Assert.Equal(EstadoDeFirma.Valida, despues.Firmas[1].Estado);
    }

    [Fact]
    public void Un_certificado_sin_uso_de_firma_es_No_valido()
    {
        var ruta = FirmadoPorElMotor(pki.Hoja(uso: X509KeyUsageFlags.KeyEncipherment), Ahora);

        var firma = Unica(ruta);

        Assert.Equal(EstadoDeFirma.NoValida, firma.Estado);
        Assert.Equal(MotivoDelEstado.CertificadoSinUsoDeFirma, firma.Motivo);
    }

    [Fact]
    public void Un_certificado_vencido_a_la_hora_declarada_es_No_valido()
    {
        var p12 = pki.Hoja(desde: Ahora.AddYears(-2), hasta: Ahora.AddDays(-1));

        var firma = Unica(FirmadoPorElMotor(p12, Ahora));

        Assert.Equal(EstadoDeFirma.NoValida, firma.Estado);
        Assert.Equal(MotivoDelEstado.CertificadoVencido, firma.Motivo);
    }

    [Fact]
    public void La_vigencia_se_comprueba_a_la_hora_declarada_y_no_a_la_de_hoy()
    {
        var p12 = pki.Hoja(desde: Ahora.AddYears(-2), hasta: Ahora.AddDays(-1));

        var firma = Unica(FirmadoPorElMotor(p12, Ahora.AddDays(-3)));

        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal(Ahora.AddDays(-3), firma.Hora);
    }

    [Fact]
    public void Con_sello_de_tiempo_la_vigencia_se_comprueba_a_la_hora_del_sello_y_es_B_T()
    {
        var p12 = pki.Hoja(desde: Ahora.AddYears(-2), hasta: Ahora.AddDays(-1));
        var horaDelSello = Ahora.AddDays(-8);
        var tsa = pki.Tsa();
        tsa.Hora = horaDelSello;

        var firma = Unica(FirmadoPorElMotor(p12, Ahora, tsa));

        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal(NivelDeFirma.PadesBT, firma.Nivel);
        Assert.Equal(horaDelSello, firma.Hora);
        Assert.True(firma.HoraConSello);
    }

    [Fact]
    public void La_hora_de_un_sello_integro_de_una_TSA_de_autoridad_desconocida_no_cuenta_para_la_vigencia()
    {
        var p12 = pki.Hoja(desde: Ahora.AddYears(-2), hasta: Ahora.AddDays(-1));
        var tsa = new TsaDePrueba { Hora = Ahora.AddDays(-8) };

        var firma = Unica(FirmadoPorElMotor(p12, Ahora, tsa));

        Assert.Equal(EstadoDeFirma.NoValida, firma.Estado);
        Assert.Equal(MotivoDelEstado.CertificadoVencido, firma.Motivo);
        Assert.Equal(NivelDeFirma.PadesBT, firma.Nivel);
        Assert.False(firma.HoraConSello);
        Assert.Equal(Ahora, firma.Hora);
    }

    [Fact]
    public void Un_sello_que_no_corresponde_a_la_firma_no_da_hora_y_la_firma_queda_en_B_B()
    {
        var p12 = pki.Hoja(desde: Ahora.AddYears(-2), hasta: Ahora.AddDays(-1));
        var tsa = pki.Tsa();
        tsa.Hora = Ahora.AddDays(-8);

        var firma = Unica(FirmadoPorElMotor(p12, Ahora, tsa, huellaAjena: true));

        Assert.Equal(EstadoDeFirma.NoValida, firma.Estado);
        Assert.Equal(MotivoDelEstado.CertificadoVencido, firma.Motivo);
        Assert.Equal(NivelDeFirma.PadesBB, firma.Nivel);
        Assert.False(firma.HoraConSello);
    }

    [Fact]
    public void Reconoce_B_LT_con_DSS_y_B_LTA_con_un_sello_de_documento_posterior()
    {
        var tsa = new TsaDePrueba();
        var bt = FirmadoPorElMotor(pki.Hoja(), Ahora, tsa);
        var lt = e.Ruta("lt.pdf");
        Fixtures.AnadirDss(bt, lt);
        var lta = e.Ruta("lta.pdf");
        Fixtures.AnadirSelloDeDocumento(lt, lta, tsa);

        Assert.Equal(NivelDeFirma.PadesBLT, Unica(lt).Nivel);
        var firma = Unica(lta);
        Assert.Equal(NivelDeFirma.PadesBLTA, firma.Nivel);
        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
    }

    [Fact]
    public void Una_firma_PKCS7_de_XETID_se_verifica_igual_con_la_hora_firmada()
    {
        var horaFirmada = Ahora.AddDays(-2);
        using var hoja = CertificadosDePrueba.Cargar(pki.Hoja(TipoClave.Rsa2048, "CN=Firmante XETID, O=Pruebas FIRMATH, C=CU", desde: Ahora.AddYears(-1)));
        var ruta = e.Ruta("xetid.pdf");
        Fixtures.FirmarPkcs7(e.Pdf(), ruta, hoja, horaFirmada, [pki.Intermedio]);

        var firma = Unica(ruta);

        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal(NivelDeFirma.Pkcs7, firma.Nivel);
        Assert.Equal(horaFirmada, firma.Hora);
        Assert.Equal("Firmante XETID", firma.Firmante!.Titular);
    }

    [Fact]
    public void Un_PDF_truncado_es_PDF_danado_y_no_un_PDF_sin_firmas()
    {
        var bytes = File.ReadAllBytes(Firmado());
        var truncado = e.Ruta("truncado.pdf");
        File.WriteAllBytes(truncado, bytes[..^40]);

        var r = CasoDeUso().Ejecutar(truncado);

        Assert.Equal(ErrorDeVerificacion.PdfDanado, r.Error);
        Assert.Empty(r.Firmas);
    }

    [Fact]
    public void Un_PDF_sin_firmas_no_tiene_firmas_ni_error()
    {
        var r = CasoDeUso().Ejecutar(e.Pdf());

        Assert.Null(r.Error);
        Assert.Empty(r.Firmas);
    }

    [Fact]
    public void Un_sello_de_documento_no_se_cuenta_como_firma()
    {
        var conSello = e.Ruta("con-sello.pdf");
        Fixtures.AnadirSelloDeDocumento(Firmado(), conSello, new TsaDePrueba());

        Assert.Equal(EstadoDeFirma.Valida, Unica(conSello).Estado);
    }

    [Theory]
    [InlineData(AlgoritmoDeCifrado.Aes256)]
    [InlineData(AlgoritmoDeCifrado.Aes128)]
    [InlineData(AlgoritmoDeCifrado.Rc4)]
    public void Firma_y_verifica_un_PDF_cifrado_con_la_contrasena_de_usuario(AlgoritmoDeCifrado algoritmo)
    {
        var cifrado = e.Ruta("cifrado.pdf");
        Fixtures.Cifrar(e.Pdf(), cifrado, algoritmo);

        var firmado = Firmado(cifrado, contrasenaPdf: Fixtures.ContrasenaDeUsuario);

        Assert.Equal(EstadoDeFirma.Valida, Unica(firmado, Fixtures.ContrasenaDeUsuario).Estado);
        Assert.Equal(ErrorDeVerificacion.PdfProtegido, CasoDeUso().Ejecutar(firmado).Error);
        Assert.Equal(ErrorDeVerificacion.ContrasenaPdfIncorrecta, CasoDeUso().Ejecutar(firmado, "otra").Error);
    }

    private sealed class RevocacionSimulada : IRevocationChecker
    {
        public EstadoDeRevocacion Estado { get; set; }

        public X509Certificate2? Consultado { get; private set; }

        public IReadOnlyList<X509Certificate2>? Cadena { get; private set; }

        public DateTimeOffset? AFecha { get; private set; }

        public bool? Permitida { get; private set; }

        /// <summary>Cumple el contrato del puerto: sin permiso, «no comprobado» sin consultar nada.</summary>
        public EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida)
        {
            Consultado = certificado;
            Cadena = cadena;
            AFecha = aFecha;
            Permitida = permitida;
            return permitida ? Estado : EstadoDeRevocacion.NoComprobado;
        }
    }
}
