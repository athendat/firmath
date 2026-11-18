using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Verificacion;

namespace Firmath.Infrastructure.Revocacion;

/// <summary>
/// Revocación provisional hasta el ticket 04 (OCSP y CRL): nunca consulta y siempre responde «no comprobado», así que
/// ninguna firma sale Válida, como mucho No comprobada.
/// </summary>
public sealed class RevocacionNoComprobada : IRevocationChecker
{
    public EstadoDeRevocacion Consultar(
        X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida) => EstadoDeRevocacion.NoComprobado;
}
