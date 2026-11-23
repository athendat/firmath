// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Certificados;
using Firmath.Core.Pdf;

namespace Firmath.Core.Verificacion;

/// <summary>El veredicto sobre una firma (glosario: Estado de firma).</summary>
public enum EstadoDeFirma { Valida, NoComprobada, DocumentoModificado, NoValida }

/// <summary>Por qué una firma tiene su estado, para que Presentation elija la frase. Sin textos de interfaz.</summary>
public enum MotivoDelEstado
{
    Ninguno,

    /// <summary>El CMS no corresponde a los bytes firmados, o el /ByteRange no tiene la forma de una firma.</summary>
    NoIntegra,

    /// <summary>Después de la firma hay revisiones que no son firmas, sellos de documento ni DSS.</summary>
    CambiosPosteriores,

    CertificadoSinUsoDeFirma,
    CertificadoVencido,
    CertificadoAunNoVigente,
    CertificadoRevocado,

    /// <summary>La cadena no termina en un ancla incluida en FIRMATH.</summary>
    AutoridadDesconocida,

    RevocacionNoComprobada,
}

/// <summary>Algoritmo de la clave pública del firmante.</summary>
public enum AlgoritmoDeClave { Desconocido, Rsa, Ecdsa }

/// <summary>
/// La clave del firmante para los detalles técnicos: RSA con su tamaño en bits (2048) o ECDSA con su curva
/// (<see cref="Curva"/> = «P-256», «P-384» o «P-521»; null si es otra).
/// </summary>
public sealed record ClaveDeFirma(AlgoritmoDeClave Algoritmo, int Bits, string? Curva)
{
    public static ClaveDeFirma De(X509Certificate2 certificado)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        using var rsa = certificado.GetRSAPublicKey();
        if (rsa is not null) return new(AlgoritmoDeClave.Rsa, rsa.KeySize, null);
        using var ec = certificado.GetECDsaPublicKey();
        if (ec is not null)
        {
            var curva = ec.ExportParameters(false).Curve.Oid?.Value switch
            {
                "1.2.840.10045.3.1.7" => "P-256",
                "1.3.132.0.34" => "P-384",
                "1.3.132.0.35" => "P-521",
                _ => null,
            };
            return new(AlgoritmoDeClave.Ecdsa, ec.KeySize, curva);
        }

        return new(AlgoritmoDeClave.Desconocido, 0, null);
    }
}

/// <summary>Formato de la firma para los detalles técnicos.</summary>
public enum NivelDeFirma { PadesBB, PadesBT, PadesBLT, PadesBLTA, Pkcs7 }

/// <summary>Por qué no se pudo verificar el documento.</summary>
public enum ErrorDeVerificacion { PdfIlegible, PdfDanado, PdfProtegido, ContrasenaPdfIncorrecta }

/// <summary>
/// Una firma del documento: <see cref="Numero"/> (1..n, en el orden en que se firmaron), la página (0 si es invisible),
/// el estado y sus datos técnicos.
/// </summary>
public sealed record FirmaVerificada(int Numero, string Campo, int Pagina, EstadoDeFirma Estado, MotivoDelEstado Motivo)
{
    public NivelDeFirma Nivel { get; init; }

    /// <summary>Titular, emisor, número de serie y huella del certificado del firmante.</summary>
    public DatosDelCertificado? Firmante { get; init; }

    public AlgoritmoHash? Hash { get; init; }

    /// <summary>El algoritmo y el tamaño (o la curva) de la clave del firmante.</summary>
    public ClaveDeFirma? Clave { get; init; }

    public string? OidResumen { get; init; }

    public string? OidFirma { get; init; }

    /// <summary>Huella del documento: el resumen de los bytes firmados.</summary>
    public byte[]? Huella { get; init; }

    /// <summary>La hora garantizada por un sello de tiempo de confianza o, si no hay, la declarada.</summary>
    public DateTimeOffset? Hora { get; init; }

    public bool HoraConSello { get; init; }

    /// <summary>La firma cubre hasta el final del archivo (no hay revisiones posteriores).</summary>
    public bool CubreTodoElDocumento { get; init; }
}

/// <summary>Con <see cref="Error"/> distinto de null no hay firmas que mostrar.</summary>
public sealed record ResultadoDeVerificacion(IReadOnlyList<FirmaVerificada> Firmas, ErrorDeVerificacion? Error);

/// <summary>
/// Caso de uso VerificarDocumento (ADR 0002 y 0003). No se fía del veredicto del motor: comprueba el CMS por su cuenta,
/// construye la cadena solo con las anclas incluidas y decide qué cambios posteriores se permiten.
/// </summary>
public sealed class VerificarDocumento(
    IPdfEngine motor, ISignatureVerifier verificador, AnclasDeConfianza anclas, IRevocationChecker revocacion, IClock reloj)
{
    private static readonly TipoDeRevision[] Permitidas = [TipoDeRevision.Firma, TipoDeRevision.SelloDeDocumento, TipoDeRevision.Dss];

    /// <param name="ruta">El PDF que se verifica.</param>
    /// <param name="contrasenaPdf">La contraseña de apertura, si el PDF la tiene.</param>
    /// <param name="comprobarEnLinea">El ajuste «Comprobar certificados en línea» (activado por defecto).</param>
    public ResultadoDeVerificacion Ejecutar(string ruta, string? contrasenaPdf = null, bool comprobarEnLinea = true)
    {
        DocumentoPdf doc;
        List<(CampoDeFirmaPdf Campo, FirmaPdfLeida Firma)> firmas;
        try
        {
            doc = motor.Abrir(ruta, contrasenaPdf);
            if (doc.Reparado) return new([], ErrorDeVerificacion.PdfDanado);
            var todas = doc.CamposDeFirma.Where(c => c.Firmado)
                .Select(c => (Campo: c, Firma: motor.LeerFirma(ruta, c.Nombre, contrasenaPdf)))
                .OrderBy(x => x.Firma.FinFirmado)
                .ToList();
            firmas = todas.Where(x => x.Firma.SubFilter != FirmaPdfLeida.SubFilterSelloDeDocumento).ToList();
        }
        catch (PdfEngineException ex)
        {
            return new([], ex.Fallo switch
            {
                FalloPdf.Protegido => ErrorDeVerificacion.PdfProtegido,
                FalloPdf.ContrasenaIncorrecta => ErrorDeVerificacion.ContrasenaPdfIncorrecta,
                FalloPdf.Danado => ErrorDeVerificacion.PdfDanado,
                _ => ErrorDeVerificacion.PdfIlegible,
            });
        }

        var bytes = File.ReadAllBytes(ruta);
        var resultado = new List<FirmaVerificada>(firmas.Count);
        foreach (var (campo, firma) in firmas)
            resultado.Add(Verificar(resultado.Count + 1, campo, firma, bytes, doc.Revisiones, comprobarEnLinea));
        return new(resultado, null);
    }

    private FirmaVerificada Verificar(
        int numero, CampoDeFirmaPdf campo, FirmaPdfLeida firma, byte[] pdf, IReadOnlyList<RevisionPdf> revisiones, bool comprobarEnLinea)
    {
        var firmados = firma.BytesFirmados(pdf);
        var cms = firmados is null ? ComprobacionDeCms.NoIntegra : verificador.Comprobar(firmados, firma.Cms);
        // Una revisión es posterior si termina más allá de lo firmado (se toleran los dos bytes del fin de línea).
        var posteriores = revisiones.Where(r => r.Fin > firma.FinFirmado + 2).ToList();
        var horaGarantizada = SelloDeConfianza(cms) ? cms.HoraDelSello : null;
        var hora = horaGarantizada ?? cms.HoraFirmada ?? firma.HoraDeclarada;

        FirmaVerificada Con(EstadoDeFirma estado, MotivoDelEstado motivo) => new(numero, campo.Nombre, campo.Pagina, estado, motivo)
        {
            Nivel = Nivel(firma, cms, posteriores),
            Firmante = cms.Firmante is { } f ? ReglasDeCertificado.Datos(f) : null,
            Hash = cms.Hash,
            Clave = cms.Firmante is { } k ? ClaveDeFirma.De(k) : null,
            OidResumen = cms.OidResumen,
            OidFirma = cms.OidFirma,
            Huella = cms.Huella,
            Hora = hora,
            HoraConSello = horaGarantizada is not null,
            CubreTodoElDocumento = posteriores.Count == 0,
        };

        if (!cms.Integra || cms.Firmante is not { } firmante) return Con(EstadoDeFirma.DocumentoModificado, MotivoDelEstado.NoIntegra);
        if (posteriores.Any(r => !Permitidas.Contains(r.Tipo))) return Con(EstadoDeFirma.DocumentoModificado, MotivoDelEstado.CambiosPosteriores);

        var momento = hora ?? reloj.Ahora;
        if (!ReglasDeCertificado.PermiteFirmar(firmante)) return Con(EstadoDeFirma.NoValida, MotivoDelEstado.CertificadoSinUsoDeFirma);
        if (momento < Utc(firmante.NotBefore)) return Con(EstadoDeFirma.NoValida, MotivoDelEstado.CertificadoAunNoVigente);
        if (momento > Utc(firmante.NotAfter)) return Con(EstadoDeFirma.NoValida, MotivoDelEstado.CertificadoVencido);

        var (confiable, vencida, cadena) = Cadena(firmante, cms.Certificados, momento);
        if (vencida) return Con(EstadoDeFirma.NoValida, MotivoDelEstado.CertificadoVencido);
        if (!confiable) return Con(EstadoDeFirma.NoComprobada, MotivoDelEstado.AutoridadDesconocida);

        // La revocación se consulta siempre a fecha de hoy: un certificado revocado no da una firma válida aunque la
        // hora declarada sea anterior a la revocación (esa hora la pone quien firma).
        return revocacion.Consultar(firmante, cadena, reloj.Ahora, comprobarEnLinea) switch
        {
            EstadoDeRevocacion.NoRevocado => Con(EstadoDeFirma.Valida, MotivoDelEstado.Ninguno),
            EstadoDeRevocacion.Revocado => Con(EstadoDeFirma.NoValida, MotivoDelEstado.CertificadoRevocado),
            _ => Con(EstadoDeFirma.NoComprobada, MotivoDelEstado.RevocacionNoComprobada),
        };
    }

    /// <summary>
    /// La hora de un sello de tiempo solo se usa para la vigencia si el token es íntegro (lo comprueba
    /// <see cref="ISignatureVerifier"/>) y la TSA es de confianza con la misma regla que el firmante (ADR 0002): su
    /// certificado tiene el uso id-kp-timeStamping y su cadena termina, a la hora del sello, en un ancla incluida. Si no,
    /// la firma se evalúa como si no tuviera sello (a la hora declarada), aunque el formato siga siendo B-T.
    /// </summary>
    private bool SelloDeConfianza(ComprobacionDeCms cms)
    {
        if (cms.HoraDelSello is not { } horaDelSello || cms.CertificadoDeLaTsa is not { } tsa) return false;
        bool usoDeSellado = tsa.Extensions.OfType<X509EnhancedKeyUsageExtension>()
            .Any(e => e.EnhancedKeyUsages.Cast<System.Security.Cryptography.Oid>().Any(o => o.Value == OidTimeStamping));
        return usoDeSellado && Cadena(tsa, cms.CertificadosDelSello, horaDelSello).Confiable;
    }

    private const string OidTimeStamping = "1.3.6.1.5.5.7.3.8";

    /// <summary>
    /// Cadena hasta un ancla incluida, sin el almacén del sistema, sin descargas y sin revocación (eso va aparte), a la
    /// hora de la firma. El uso de clave del firmante se comprueba aparte.
    /// </summary>
    private (bool Confiable, bool Vencida, IReadOnlyList<X509Certificate2> Cadena) Cadena(
        X509Certificate2 firmante, IReadOnlyList<X509Certificate2> delCms, DateTimeOffset momento)
    {
        using var cadena = new X509Chain();
        var p = cadena.ChainPolicy;
        p.TrustMode = X509ChainTrustMode.CustomRootTrust;
        p.CustomTrustStore.AddRange(anclas.Anclas.ToArray());
        p.ExtraStore.AddRange(anclas.Intermedios.ToArray());
        p.ExtraStore.AddRange(delCms.ToArray());
        p.RevocationMode = X509RevocationMode.NoCheck;
        p.DisableCertificateDownloads = true;
        p.VerificationFlags = X509VerificationFlags.IgnoreWrongUsage;
        p.VerificationTime = momento.UtcDateTime;
        p.VerificationTimeIgnored = false;

        bool construida = cadena.Build(firmante);
        var estados = cadena.ChainElements.SelectMany(el => el.ChainElementStatus).Select(s => s.Status)
            .Concat(cadena.ChainStatus.Select(s => s.Status))
            .Aggregate(X509ChainStatusFlags.NoError, (a, b) => a | b);
        var certificados = cadena.ChainElements.Select(el => el.Certificate).ToList();
        var ultimo = certificados.Count > 0 ? certificados[^1] : null;
        bool terminaEnAncla = ultimo is not null && anclas.Anclas.Any(a => a.RawData.AsSpan().SequenceEqual(ultimo.RawData));

        bool vencida = terminaEnAncla && (estados & X509ChainStatusFlags.NotTimeValid) != 0
            && (estados & ~(X509ChainStatusFlags.NotTimeValid | X509ChainStatusFlags.NotTimeNested)) == 0;
        bool confiable = construida && terminaEnAncla && estados == X509ChainStatusFlags.NoError;
        return (confiable, vencida, certificados);
    }

    /// <summary>
    /// PKCS#7 si no es PAdES. Si no, B-B; B-T con sello de la firma; B-LT si además hay un DSS posterior; B-LTA si
    /// después de ese DSS hay un sello de documento.
    /// </summary>
    private static NivelDeFirma Nivel(FirmaPdfLeida firma, ComprobacionDeCms cms, List<RevisionPdf> posteriores)
    {
        if (firma.SubFilter != FirmaPdfLeida.SubFilterPades) return NivelDeFirma.Pkcs7;
        if (cms.HoraDelSello is null) return NivelDeFirma.PadesBB;
        var dss = posteriores.FirstOrDefault(r => r.Tipo == TipoDeRevision.Dss);
        if (dss is null) return NivelDeFirma.PadesBT;
        return posteriores.Any(r => r.Tipo == TipoDeRevision.SelloDeDocumento && r.Numero > dss.Numero) ? NivelDeFirma.PadesBLTA : NivelDeFirma.PadesBLT;
    }

    private static DateTimeOffset Utc(DateTime d) => new(d.ToUniversalTime(), TimeSpan.Zero);
}
