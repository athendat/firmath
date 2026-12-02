// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Core.Verificacion;

namespace Firmath.Core.Tests;

/// <summary>
/// ADR 0006: Verificar y Firmar no reciben el puerto de revocación en línea. Así no pueden consultarlo aunque alguien
/// lo registre en la composición; volver a pedirlo en el constructor hace fallar esta prueba.
/// </summary>
public sealed class SinRevocacionEnLineaTests
{
    [Theory]
    [InlineData(typeof(VerificarDocumento))]
    [InlineData(typeof(FirmarDocumento))]
    public void El_constructor_no_recibe_el_puerto_de_revocacion(Type casoDeUso)
    {
        var parametros = casoDeUso.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType).ToList();

        Assert.DoesNotContain(typeof(IRevocationChecker), parametros);
    }
}
