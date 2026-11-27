// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Pdf;

namespace Firmath.Core.Certificados;

/// <summary>Por qué no se puede usar un certificado, sin textos de interfaz.</summary>
public enum ErrorDeCertificado
{
    ContrasenaIncorrecta,

    /// <summary>No es un .p12/.pfx legible, no trae la clave privada o la clave no es RSA ni ECDSA.</summary>
    ArchivoNoValido,

    /// <summary>El certificado no permite firmar documentos (sin digitalSignature ni nonRepudiation).</summary>
    SinUsoDeFirma,

    Vencido,

    AunNoVigente,
}

/// <summary>Persona natural o jurídica, según la heurística de la demo.</summary>
public enum TipoDeTitular { PersonaNatural, PersonaJuridica, SinDeterminar }

/// <summary>
/// Datos visibles de un certificado. <c>Emisor</c> es el nombre común (CN) de quien lo emitió, o su O si no tiene CN, o su
/// nombre simple; nunca la organización del titular.
/// </summary>
public sealed record DatosDelCertificado(
    string Titular, string Emisor, TipoDeTitular Tipo, DateTimeOffset ValidoDesde, DateTimeOffset ValidoHasta, string Huella, string NumeroSerie);

/// <summary>Lo que devuelve la lectura de un PKCS#12: el certificado abierto o el motivo del fallo.</summary>
public sealed record LecturaPkcs12(CertificadoAbierto? Certificado, ErrorDeCertificado? Error);

/// <summary>Abre un PKCS#12 con la clave solo en memoria (Infrastructure).</summary>
public interface ILectorPkcs12
{
    LecturaPkcs12 Leer(byte[] pkcs12, string contrasena);
}

/// <summary>
/// Resultado de importar: con <see cref="Error"/> null, <see cref="Certificado"/> y <see cref="Datos"/> están presentes
/// y quien llama debe liberar el certificado.
/// </summary>
public sealed record ResultadoDeImportacion(CertificadoAbierto? Certificado, DatosDelCertificado? Datos, ErrorDeCertificado? Error);

/// <summary>Caso de uso ImportarCertificado (en memoria): abre el .p12 y comprueba que sirve para firmar hoy.</summary>
public sealed class ImportarCertificado(ILectorPkcs12 lector, IClock reloj)
{
    public ResultadoDeImportacion Ejecutar(byte[] pkcs12, string contrasena)
    {
        var lectura = lector.Leer(pkcs12, contrasena);
        if (lectura.Certificado is not { } abierto) return new(null, null, lectura.Error ?? ErrorDeCertificado.ArchivoNoValido);

        if (ReglasDeCertificado.ComprobarParaFirmar(abierto.Certificado, reloj.Ahora) is { } error)
        {
            abierto.Dispose();
            return new(null, null, error);
        }
        return new(abierto, ReglasDeCertificado.Datos(abierto.Certificado), null);
    }
}

/// <summary>Reglas de FIRMATH sobre certificados, independientes del motor y de la plataforma.</summary>
public static class ReglasDeCertificado
{
    private const string OidCn = "2.5.4.3";
    private const string OidO = "2.5.4.10";
    private const string OidGivenName = "2.5.4.42";
    private const string OidSurname = "2.5.4.4";

    private static readonly string[] FormasSocietarias =
        ["S.A.", "S.R.L.", "SRL", "MIPYME", "EMPRESA", "SUCURSAL", "COOPERATIVA", "UNIDAD", "MINISTERIO", "GRUPO", "AGENCIA"];

    /// <summary>Vigencia en <paramref name="ahora"/> y uso de firma. Null si se puede firmar.</summary>
    public static ErrorDeCertificado? ComprobarParaFirmar(X509Certificate2 c, DateTimeOffset ahora)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!PermiteFirmar(c)) return ErrorDeCertificado.SinUsoDeFirma;
        if (ahora < new DateTimeOffset(c.NotBefore.ToUniversalTime(), TimeSpan.Zero)) return ErrorDeCertificado.AunNoVigente;
        if (ahora > new DateTimeOffset(c.NotAfter.ToUniversalTime(), TimeSpan.Zero)) return ErrorDeCertificado.Vencido;
        return null;
    }

    /// <summary>
    /// Exige digitalSignature o nonRepudiation en keyUsage. Sin la extensión, el certificado no restringe su uso
    /// (RFC 5280, 4.2.1.3) y se admite.
    /// </summary>
    public static bool PermiteFirmar(X509Certificate2 c)
    {
        ArgumentNullException.ThrowIfNull(c);
        var uso = c.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
        return uso is null || (uso.KeyUsages & (X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation)) != 0;
    }

    /// <summary>SHA-256 para RSA y P-256, SHA-384 para P-384 y SHA-512 para P-521.</summary>
    public static AlgoritmoHash HashSegunClave(X509Certificate2 c)
    {
        ArgumentNullException.ThrowIfNull(c);
        using var ec = c.GetECDsaPublicKey();
        return ec?.KeySize switch
        {
            384 => AlgoritmoHash.Sha384,
            521 => AlgoritmoHash.Sha512,
            _ => AlgoritmoHash.Sha256,
        };
    }

    public static DatosDelCertificado Datos(X509Certificate2 c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return new(
            Atributo(c.SubjectName, OidCn) ?? c.GetNameInfo(X509NameType.SimpleName, false),
            Atributo(c.IssuerName, OidCn) ?? Atributo(c.IssuerName, OidO) ?? c.GetNameInfo(X509NameType.SimpleName, true),
            Tipo(c.SubjectName),
            new DateTimeOffset(c.NotBefore.ToUniversalTime(), TimeSpan.Zero),
            new DateTimeOffset(c.NotAfter.ToUniversalTime(), TimeSpan.Zero),
            c.Thumbprint,
            c.SerialNumber);
    }

    /// <summary>
    /// Heurística de la demo: givenName o surname → natural; O igual a CN o CN con forma societaria → jurídica;
    /// sin O → natural; CN de dos o más palabras → natural; si no, sin determinar.
    /// </summary>
    public static TipoDeTitular Tipo(X500DistinguishedName sujeto)
    {
        ArgumentNullException.ThrowIfNull(sujeto);
        var cn = Atributo(sujeto, OidCn) ?? "";
        var o = Atributo(sujeto, OidO);
        if (Atributo(sujeto, OidGivenName) is not null || Atributo(sujeto, OidSurname) is not null) return TipoDeTitular.PersonaNatural;
        if (o is not null && string.Equals(o, cn, StringComparison.OrdinalIgnoreCase)) return TipoDeTitular.PersonaJuridica;
        if (FormasSocietarias.Any(f => cn.Contains(f, StringComparison.OrdinalIgnoreCase))) return TipoDeTitular.PersonaJuridica;
        if (o is null) return TipoDeTitular.PersonaNatural;
        return cn.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 2 ? TipoDeTitular.PersonaNatural : TipoDeTitular.SinDeterminar;
    }

    private static string? Atributo(X500DistinguishedName nombre, string oid)
    {
        foreach (var rdn in nombre.EnumerateRelativeDistinguishedNames())
        {
            if (rdn.HasMultipleElements) continue;
            if (rdn.GetSingleElementType().Value == oid && rdn.GetSingleElementValue() is { } v && !string.IsNullOrWhiteSpace(v)) return v.Trim();
        }
        return null;
    }
}
