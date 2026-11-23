// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Verificacion;

using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Oiw;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Extension;

using CertificadoBc = Org.BouncyCastle.X509.X509Certificate;

namespace Firmath.Infrastructure.Revocacion;

/// <summary>
/// Revocación en línea con BouncyCastle: primero OCSP (las direcciones del AIA del certificado) y, si no da una respuesta
/// fiable, la CRL (sus puntos de distribución HTTP). Solo se envían el emisor y el número de serie (OCSP) o nada (CRL):
/// el documento nunca sale del equipo. Una respuesta solo cuenta si la firma el emisor (o un respondedor OCSP que él
/// autoriza) y está vigente a la fecha pedida. Nunca lanza: cualquier fallo es «no comprobado».
/// </summary>
/// <remarks>
/// El puerto es síncrono (VerificarDocumento lo es); los casos de uso se ejecutan fuera del hilo de interfaz.
/// Solo se consulta el certificado del firmante, no los intermedios.
/// </remarks>
public sealed class RevocacionEnLinea(HttpClient http) : IRevocationChecker
{
    private const string OidOcspSigning = "1.3.6.1.5.5.7.3.9";

    /// <summary>Margen para los relojes desajustados del respondedor y del equipo.</summary>
    private static readonly TimeSpan Margen = TimeSpan.FromMinutes(5);

    public EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        ArgumentNullException.ThrowIfNull(cadena);
        if (!permitida || cadena.Count < 2) return EstadoDeRevocacion.NoComprobado;

        var parser = new X509CertificateParser();
        var certBc = parser.ReadCertificate(certificado.RawData);
        var emisorBc = parser.ReadCertificate(cadena[1].RawData);
        var fecha = aFecha.UtcDateTime;

        foreach (var url in DireccionesOcsp(certificado))
        {
            if (Intentar(() => Ocsp(url, certBc, emisorBc, fecha)) is { } estado) return estado;
        }
        foreach (var url in DireccionesCrl(certBc))
        {
            if (Intentar(() => Crl(url, certBc, emisorBc, fecha)) is { } estado) return estado;
        }
        return EstadoDeRevocacion.NoComprobado;
    }

    /// <summary>Ejecuta una consulta; sin red, sin respuesta o con una respuesta que no se entiende, no hay resultado.</summary>
    private static EstadoDeRevocacion? Intentar(Func<EstadoDeRevocacion?> consulta)
    {
        try
        {
            return consulta();
        }
#pragma warning disable CA1031 // El puerto nunca lanza: red, HTTP, ASN.1 o firma incorrecta cuentan igual, «sin resultado».
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }

    private EstadoDeRevocacion? Ocsp(Uri url, CertificadoBc certBc, CertificadoBc emisorBc, DateTime fecha)
    {
        var id = new CertificateID(new AlgorithmIdentifier(OiwObjectIdentifiers.IdSha1, DerNull.Instance), emisorBc, certBc.SerialNumber);
        var generador = new OcspReqGenerator();
        generador.AddRequest(id);
        using var contenido = new ByteArrayContent(generador.Generate().GetEncoded());
        contenido.Headers.ContentType = new MediaTypeHeaderValue("application/ocsp-request");
        using var mensaje = new HttpRequestMessage(HttpMethod.Post, url) { Content = contenido };

        var respuesta = new OcspResp(Enviar(mensaje));
        if (respuesta.Status != OcspRespStatus.Successful || respuesta.GetResponseObject() is not BasicOcspResp basica) return null;
        if (!FirmadaPorElEmisorOAutorizado(basica, emisorBc, fecha)) return null;

        foreach (var unica in basica.Responses)
        {
            if (!unica.GetCertID().Equals(id) || !Vigente(unica.ThisUpdate, unica.NextUpdate, fecha)) continue;
            return unica.GetCertStatus() switch
            {
                null => EstadoDeRevocacion.NoRevocado, // CertificateStatus.Good
                RevokedStatus => EstadoDeRevocacion.Revocado,
                _ => null, // UnknownStatus: el respondedor no lo conoce; se prueba la CRL
            };
        }
        return null;
    }

    /// <summary>La firma el emisor, o un certificado con el uso OCSPSigning que el emisor firmó y que está vigente.</summary>
    private static bool FirmadaPorElEmisorOAutorizado(BasicOcspResp basica, CertificadoBc emisorBc, DateTime fecha)
    {
        if (basica.Verify(emisorBc.GetPublicKey())) return true;
        foreach (var respondedor in basica.GetCerts() ?? [])
        {
            if (!respondedor.IssuerDN.Equivalent(emisorBc.SubjectDN) || !respondedor.IsValid(fecha)) continue;
            if (respondedor.GetExtendedKeyUsage()?.Any(o => o.Id == OidOcspSigning) != true) continue;
            if (respondedor.IsSignatureValid(emisorBc.GetPublicKey()) && basica.Verify(respondedor.GetPublicKey())) return true;
        }
        return false;
    }

    private EstadoDeRevocacion? Crl(Uri url, CertificadoBc certBc, CertificadoBc emisorBc, DateTime fecha)
    {
        using var mensaje = new HttpRequestMessage(HttpMethod.Get, url);
        var crl = new X509CrlParser().ReadCrl(Enviar(mensaje));
        if (crl is null || !crl.IssuerDN.Equivalent(emisorBc.SubjectDN) || !Vigente(crl.ThisUpdate, crl.NextUpdate, fecha)) return null;
        crl.Verify(new Asn1VerifierFactoryProvider(emisorBc.GetPublicKey())); // lanza si no la firma el emisor
        return crl.IsRevoked(certBc) ? EstadoDeRevocacion.Revocado : EstadoDeRevocacion.NoRevocado;
    }

    private static bool Vigente(DateTime desde, DateTime? hasta, DateTime fecha) =>
        desde <= fecha + Margen && (hasta is null || hasta.Value >= fecha - Margen);

    private byte[] Enviar(HttpRequestMessage mensaje)
    {
        using var respuesta = http.SendAsync(mensaje).ConfigureAwait(false).GetAwaiter().GetResult();
        respuesta.EnsureSuccessStatusCode();
        return respuesta.Content.ReadAsByteArrayAsync().ConfigureAwait(false).GetAwaiter().GetResult();
    }

    private static IEnumerable<Uri> DireccionesOcsp(X509Certificate2 certificado) =>
        certificado.Extensions.OfType<X509AuthorityInformationAccessExtension>()
            .SelectMany(e => e.EnumerateOcspUris())
            .Select(Http)
            .OfType<Uri>();

    /// <summary>Las direcciones HTTP de los puntos de distribución de la CRL (las LDAP se ignoran).</summary>
    private static List<Uri> DireccionesCrl(CertificadoBc certBc)
    {
        var valor = certBc.GetExtensionValue(X509Extensions.CrlDistributionPoints);
        if (valor is null) return [];
        var puntos = CrlDistPoint.GetInstance(X509ExtensionUtilities.FromExtensionValue(valor)).GetDistributionPoints();
        return puntos
            .Select(p => p.DistributionPointName)
            .Where(n => n is not null && n.Type == DistributionPointName.FullName)
            .SelectMany(n => GeneralNames.GetInstance(n.Name).GetNames())
            .Where(g => g.TagNo == GeneralName.UniformResourceIdentifier)
            .Select(g => Http(DerIA5String.GetInstance(g.Name).GetString()))
            .OfType<Uri>()
            .ToList();
    }

    private static Uri? Http(string texto) =>
        Uri.TryCreate(texto, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) ? uri : null;
}
