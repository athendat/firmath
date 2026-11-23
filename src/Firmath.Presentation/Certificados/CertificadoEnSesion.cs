// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;

namespace Firmath.Presentation.Certificados;

/// <summary>
/// El certificado elegido durante esta sesión. Solo vive en memoria: guarda el archivo .p12 tal como lo
/// entregó la autoridad (sigue cifrado con su contraseña) y los datos visibles. La contraseña nunca se guarda,
/// así que hay que escribirla en cada firma.
/// </summary>
public sealed class CertificadoEnSesion
{
    /// <summary>Si ya se eligió un certificado.</summary>
    public bool HayCertificado => Pkcs12 is not null;

    /// <summary>El archivo del certificado, cifrado con su contraseña.</summary>
    public byte[]? Pkcs12 { get; private set; }

    /// <summary>Los datos visibles del certificado elegido.</summary>
    public DatosDelCertificado? Datos { get; private set; }

    /// <summary>Recuerda el certificado hasta que se cierre la app.</summary>
    public void Elegir(byte[] pkcs12, DatosDelCertificado datos)
    {
        ArgumentNullException.ThrowIfNull(pkcs12);
        ArgumentNullException.ThrowIfNull(datos);
        Pkcs12 = pkcs12;
        Datos = datos;
    }

    /// <summary>Olvida el certificado elegido (por ejemplo, porque se quitó de Mis certificados).</summary>
    public void Limpiar()
    {
        Pkcs12 = null;
        Datos = null;
    }
}
