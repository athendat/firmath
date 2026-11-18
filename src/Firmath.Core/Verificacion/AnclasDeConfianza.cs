using System.Security.Cryptography.X509Certificates;

namespace Firmath.Core.Verificacion;

/// <summary>
/// Los certificados de confianza de FIRMATH (ADR 0002). Los autofirmados son <see cref="Anclas"/>: las únicas raíces en
/// las que puede terminar una cadena. El resto son <see cref="Intermedios"/>: solo sirven para completar la cadena.
/// Nunca se usa el almacén del sistema.
/// </summary>
public sealed class AnclasDeConfianza
{
    public AnclasDeConfianza(IEnumerable<X509Certificate2> certificados)
    {
        ArgumentNullException.ThrowIfNull(certificados);
        var todos = certificados.ToList();
        Anclas = todos.Where(EsAutofirmado).ToList();
        Intermedios = todos.Where(c => !EsAutofirmado(c)).ToList();
    }

    public IReadOnlyList<X509Certificate2> Anclas { get; }

    public IReadOnlyList<X509Certificate2> Intermedios { get; }

    private static bool EsAutofirmado(X509Certificate2 c) => c.SubjectName.RawData.AsSpan().SequenceEqual(c.IssuerName.RawData);
}

/// <summary>Resultado de consultar si un certificado está revocado, siempre a fecha de hoy.</summary>
public enum EstadoDeRevocacion
{
    NoRevocado,
    Revocado,

    /// <summary>No se pudo consultar: sin red, sin servicio o con la opción apagada.</summary>
    NoComprobado,
}

/// <summary>Consulta la revocación del certificado del firmante (Infrastructure: OCSP y CRL a partir del ticket 04).</summary>
public interface IRevocationChecker
{
    /// <param name="certificado">El certificado del firmante.</param>
    /// <param name="cadena">La cadena ya construida, del firmante al ancla.</param>
    EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena);
}
