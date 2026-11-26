// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;

namespace Firmath.Presentation.Certificados;

/// <summary>
/// La etiqueta de un certificado según su estado: la que usan la píldora de la Mesa (MAUI) y la tarjeta de la barra
/// lateral (Windows). La lógica de «vence pronto» vive aquí, en un solo sitio.
/// </summary>
public static class EtiquetaDelCertificado
{
    /// <summary>«María Pérez Díaz · vigente hasta mar. 2028», «· vence pronto» o «· vencido», y su versión para lectores de pantalla.</summary>
    public static (string Visible, string Accesible) De(EstadoDeCertificado estado, DatosDelCertificado datos) => estado switch
    {
        EstadoDeCertificado.Vigente => (
            Formato.Aplicar(Textos.Certificados_EtiquetaVigente, datos.Titular, FechasEnEspanol.MesCorto(datos.ValidoHasta)),
            Formato.Aplicar(Textos.Certificados_EtiquetaAccesibleVigente, datos.Titular, FechasEnEspanol.MesYAnio(datos.ValidoHasta))),
        EstadoDeCertificado.VencePronto => (
            Formato.Aplicar(Textos.Certificados_EtiquetaVencePronto, datos.Titular),
            Formato.Aplicar(Textos.Certificados_EtiquetaAccesibleVencePronto, datos.Titular)),
        _ => (
            Formato.Aplicar(Textos.Certificados_EtiquetaVencido, datos.Titular),
            Formato.Aplicar(Textos.Certificados_EtiquetaAccesibleVencido, datos.Titular)),
    };
}
