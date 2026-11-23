// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Core.Pdf;

namespace Firmath.Core.Tests;

/// <summary>Para las pruebas que firman sin sello de tiempo: si alguien llegara a pedirlo, la prueba falla.</summary>
internal sealed class TsaQueNoSeUsa : ITimestampClient
{
    public byte[] Sellar(Uri direccion, byte[] huella, AlgoritmoHash hash) =>
        throw new InvalidOperationException("Esta prueba no debía pedir un sello de tiempo.");
}
