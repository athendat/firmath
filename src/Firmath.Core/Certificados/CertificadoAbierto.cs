// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography.X509Certificates;

namespace Firmath.Core.Certificados;

/// <summary>
/// Certificado abierto con su clave privada, que solo vive en memoria, y los intermedios que venían en el .p12.
/// Hay que liberarlo en cuanto se termina de firmar.
/// </summary>
public sealed class CertificadoAbierto(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> intermedios) : IDisposable
{
    public X509Certificate2 Certificado { get; } = certificado;

    public IReadOnlyList<X509Certificate2> Intermedios { get; } = intermedios;

    public void Dispose()
    {
        Certificado.Dispose();
        foreach (var c in Intermedios) c.Dispose();
    }
}

/// <summary>Construye el CMS <c>ETSI.CAdES.detached</c> de una firma (Infrastructure).</summary>
public interface IFirmanteCms
{
    byte[] Firmar(byte[] bytesFirmados, CertificadoAbierto certificado, Pdf.AlgoritmoHash hash);
}
