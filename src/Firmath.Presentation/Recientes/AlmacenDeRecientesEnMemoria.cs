// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Recientes;

/// <summary>
/// Almacén de recientes que solo vive mientras dure la app. Es el de por defecto de la composición de
/// Presentation: cada plataforma registra el suyo después (en Windows, un JSON en LocalState) y las
/// pruebas S3 usan este.
/// </summary>
public sealed class AlmacenDeRecientesEnMemoria : IRecentDocumentsStore
{
    private List<RecienteDeFirmado> _recientes = [];

    /// <inheritdoc />
    public IReadOnlyList<RecienteDeFirmado> Leer() => [.. _recientes];

    /// <inheritdoc />
    public void Guardar(IReadOnlyList<RecienteDeFirmado> recientes)
    {
        ArgumentNullException.ThrowIfNull(recientes);
        _recientes = [.. recientes];
    }
}
