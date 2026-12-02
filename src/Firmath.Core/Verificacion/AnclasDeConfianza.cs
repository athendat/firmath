// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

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

/// <summary>
/// Consulta en línea si el certificado del firmante está revocado (Infrastructure: primero OCSP y, si falla, CRL). Solo
/// envía datos del certificado, nunca el documento. Nunca lanza: cualquier fallo es <see cref="EstadoDeRevocacion.NoComprobado"/>.
/// Fuera de la 1.0 (ADR 0006) ni VerificarDocumento ni FirmarDocumento la llaman, y la implementación no está registrada.
/// </summary>
public interface IRevocationChecker
{
    /// <param name="certificado">El certificado del firmante.</param>
    /// <param name="cadena">La cadena ya construida, del firmante al ancla.</param>
    /// <param name="aFecha">La fecha a la que se pregunta: siempre hoy, sea cual sea la hora de la firma.</param>
    /// <param name="permitida">Si es false no se abre ninguna conexión y se devuelve <see cref="EstadoDeRevocacion.NoComprobado"/>.</param>
    EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida);
}
