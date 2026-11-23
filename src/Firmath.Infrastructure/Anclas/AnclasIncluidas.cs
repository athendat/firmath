// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Verificacion;

namespace Firmath.Infrastructure.Anclas;

/// <summary>
/// Los certificados de confianza que FIRMATH lleva dentro: cada <c>.cer</c> de la carpeta <c>Anclas/</c> se incrusta
/// como recurso al compilar, así que para añadir un intermedio basta con soltar su <c>.cer</c> ahí (ver README).
/// Los autofirmados son anclas y el resto, intermedios (<see cref="AnclasDeConfianza"/>).
/// </summary>
public static class AnclasIncluidas
{
    private const string Prefijo = "Firmath.Infrastructure.Anclas.";

    public static AnclasDeConfianza Cargar()
    {
        var ensamblado = typeof(AnclasIncluidas).Assembly;
        var certificados = new List<X509Certificate2>();
        foreach (var nombre in ensamblado.GetManifestResourceNames()
                     .Where(n => n.StartsWith(Prefijo, StringComparison.Ordinal) && n.EndsWith(".cer", StringComparison.OrdinalIgnoreCase))
                     .Order(StringComparer.Ordinal))
        {
            using var flujo = ensamblado.GetManifestResourceStream(nombre)!;
            using var memoria = new MemoryStream();
            flujo.CopyTo(memoria);
            certificados.Add(X509CertificateLoader.LoadCertificate(memoria.ToArray()));
        }
        return new AnclasDeConfianza(certificados);
    }
}
