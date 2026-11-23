// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Firma;

/// <summary>
/// Almacén de la única colocación recordada (ajuste «Recordar dónde coloco la firma»). Cada plataforma lo implementa;
/// en memoria es el valor por defecto. <see cref="Guardar"/> lanza <see cref="IOException"/> o
/// <see cref="UnauthorizedAccessException"/> si no puede escribir.
/// </summary>
public interface IColocacionRecordadaStore
{
    /// <summary>La colocación guardada, o null si no hay ninguna.</summary>
    ColocacionRecordada? Leer();

    /// <summary>Reemplaza la colocación guardada por esta.</summary>
    void Guardar(ColocacionRecordada colocacion);
}
