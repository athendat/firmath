// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;

namespace Firmath.Core.Tests;

public sealed class ClasificarErrorDeEscrituraTests
{
    [Fact]
    public void Un_IOException_con_ERROR_DISK_FULL_es_SinEspacio()
    {
        var ex = new IOException("No queda espacio en el disco.", unchecked((int)0x80070070));

        Assert.Equal(ErrorDeFirma.SinEspacio, FirmarDocumento.ClasificarErrorDeEscritura(ex));
    }

    [Fact]
    public void Un_IOException_con_ERROR_HANDLE_DISK_FULL_es_SinEspacio()
    {
        var ex = new IOException("Disco lleno al escribir.", unchecked((int)0x80070027));

        Assert.Equal(ErrorDeFirma.SinEspacio, FirmarDocumento.ClasificarErrorDeEscritura(ex));
    }

    [Fact]
    public void Un_IOException_con_el_mensaje_de_Android_es_SinEspacio()
    {
        var ex = new IOException("write failed: No space left on device");

        Assert.Equal(ErrorDeFirma.SinEspacio, FirmarDocumento.ClasificarErrorDeEscritura(ex));
    }

    [Fact]
    public void Cualquier_otro_IOException_es_SinPermisoParaGuardar()
    {
        var ex = new IOException("El archivo está en uso por otro proceso.");

        Assert.Equal(ErrorDeFirma.SinPermisoParaGuardar, FirmarDocumento.ClasificarErrorDeEscritura(ex));
    }
}
