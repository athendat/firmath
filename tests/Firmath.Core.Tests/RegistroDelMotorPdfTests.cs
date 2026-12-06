// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;
using Firmath.Core.Pdf;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Core.Tests;

public sealed class RegistroDelMotorPdfTests
{
    [Fact]
    public void El_motor_elegido_al_compilar_es_el_que_se_resuelve_como_IPdfEngine()
    {
        using var proveedor = new ServiceCollection()
            .AddFirmathPdf<MotorDePrueba>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var motor = proveedor.GetRequiredService<IPdfEngine>();

        Assert.IsType<MotorDePrueba>(motor);
        Assert.Same(motor, proveedor.GetRequiredService<IPdfEngine>());
    }

    private sealed class MotorDePrueba : IPdfEngine
    {
        public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) => throw new NotSupportedException();

        public FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null) => throw new NotSupportedException();

        public ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion) => throw new NotSupportedException();

        public byte[] DecryptToMemory(string path, string pdfPassword) => throw new NotSupportedException();
    }
}
