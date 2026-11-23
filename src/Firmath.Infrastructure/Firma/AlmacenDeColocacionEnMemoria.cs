// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;

namespace Firmath.Infrastructure.Firma;

/// <summary>Almacén de la colocación recordada sin disco: valor por defecto hasta que la plataforma registre el suyo.</summary>
public sealed class AlmacenDeColocacionEnMemoria : IColocacionRecordadaStore
{
    private ColocacionRecordada? _ultima;

    /// <inheritdoc />
    public ColocacionRecordada? Leer() => _ultima;

    /// <inheritdoc />
    public void Guardar(ColocacionRecordada colocacion)
    {
        ArgumentNullException.ThrowIfNull(colocacion);
        _ultima = colocacion;
    }
}
