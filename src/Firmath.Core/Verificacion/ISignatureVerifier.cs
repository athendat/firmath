using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Pdf;

namespace Firmath.Core.Verificacion;

/// <summary>
/// Comprueba un CMS desacoplado frente a los bytes que firma (Infrastructure). Es la comprobación de integridad propia
/// de FIRMATH: no se fía del veredicto del motor PDF.
/// </summary>
public interface ISignatureVerifier
{
    /// <summary>
    /// Comprueba la firma y el message-digest del CMS sobre <paramref name="bytesFirmados"/>. El CMS puede traer
    /// ceros de relleno al final. Nunca lanza por un CMS ilegible: devuelve <see cref="ComprobacionDeCms.Integra"/> = false.
    /// </summary>
    ComprobacionDeCms Comprobar(byte[] bytesFirmados, byte[] cms);
}

/// <summary>
/// Resultado de comprobar un CMS. Con <see cref="Integra"/> = false el resto puede faltar. Los OID se dan tal cual para
/// los detalles técnicos.
/// </summary>
public sealed record ComprobacionDeCms(bool Integra)
{
    public static ComprobacionDeCms NoIntegra { get; } = new(false);

    /// <summary>El certificado del firmante.</summary>
    public X509Certificate2? Firmante { get; init; }

    /// <summary>Todos los certificados que trae el CMS (sirven para completar la cadena).</summary>
    public IReadOnlyList<X509Certificate2> Certificados { get; init; } = [];

    /// <summary>El resumen, si es uno de los que FIRMATH conoce.</summary>
    public AlgoritmoHash? Hash { get; init; }

    public string? OidResumen { get; init; }

    public string? OidFirma { get; init; }

    /// <summary>La huella del documento: el resumen de los bytes firmados.</summary>
    public byte[]? Huella { get; init; }

    /// <summary>La hora garantizada por un sello de tiempo de la firma válido, si lo hay.</summary>
    public DateTimeOffset? HoraDelSello { get; init; }

    /// <summary>El atributo firmado signing-time, si lo hay (habitual en PKCS#7; FIRMATH no lo pone).</summary>
    public DateTimeOffset? HoraFirmada { get; init; }
}
