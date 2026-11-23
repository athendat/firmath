// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;

namespace Firmath.Infrastructure.Certificados;

/// <summary>
/// Almacén de certificados que solo vive mientras dure la app. Es el de por defecto: cada plataforma
/// registra el suyo (en Windows, DPAPI) y las pruebas S1 y S3 usan este.
/// </summary>
public sealed class AlmacenDeCertificadosEnMemoria : ICertificateStore
{
    private readonly List<CertificadoGuardado> _guardados = [];

    /// <inheritdoc />
    public IReadOnlyList<CertificadoGuardado> Listar() => [.. _guardados];

    /// <inheritdoc />
    public void Guardar(CertificadoGuardado certificado)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        Quitar(certificado.Datos.Huella);
        _guardados.Add(certificado);
    }

    /// <inheritdoc />
    public void Quitar(string huella) => _guardados.RemoveAll(c => c.Datos.Huella == huella);
}
