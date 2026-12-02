// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

/// <summary>
/// Clasificación por bytes de un archivo recibido: un certificado (DER o BER con longitud indefinida) frente a lo demás.
/// </summary>
public sealed class ArchivoRecibidoTests : IDisposable
{
    private readonly Entorno _entorno = new();

    public void Dispose() => _entorno.Dispose();

    [Fact]
    public void Un_certificado_con_longitud_indefinida_se_reconoce_como_certificado()
    {
        var ber = CertificadosDePrueba.CodificadoEnBerIndefinido(CertificadosDePrueba.Pkcs12());
        var ruta = _entorno.Ruta("certificado-ber.p12");
        File.WriteAllBytes(ruta, ber);

        Assert.True(ArchivoRecibido.EsCertificado(ruta));
    }
}
