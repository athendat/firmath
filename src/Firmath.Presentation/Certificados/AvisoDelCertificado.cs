// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;
using Firmath.Core.Certificados;

namespace Firmath.Presentation.Certificados;

/// <summary>
/// El aviso de la Mesa cuando un certificado vence pronto (historias 22 y 23). Elige cuál avisa entre los certificados en
/// juego (los recordados y el activo, aunque no esté recordado) y arma la frase. Vive junto a la tarjeta del certificado.
/// </summary>
public static class AvisoDelCertificado
{
    /// <summary>
    /// El aviso, o vacío si ningún certificado en juego vence dentro de <see cref="GestionarCertificados.DiasDeAviso"/> días.
    /// Avisa del activo si es uno de los que vencen pronto; si no, del que antes venza. Con un solo certificado en juego la
    /// frase no lo nombra; con más, dice de quién es, para saber cuál renovar.
    /// </summary>
    /// <param name="gestion">Los certificados recordados y su estado.</param>
    /// <param name="activo">El certificado con el que se firma en esta sesión, si hay uno.</param>
    public static string Texto(GestionarCertificados gestion, DatosDelCertificado? activo)
    {
        var listado = gestion.Listar();
        var enJuego = listado.Select(c => (Datos: c.Datos, Estado: c.Estado)).ToList();
        if (activo is not null && listado.All(c => c.Datos.Huella != activo.Huella))
        {
            enJuego.Add((activo, gestion.EstadoDe(activo)));
        }

        var prontos = enJuego.Where(c => c.Estado == EstadoDeCertificado.VencePronto).Select(c => c.Datos).ToList();
        if (prontos.Count == 0)
        {
            return string.Empty;
        }

        var elegido = activo is not null && prontos.Any(p => p.Huella == activo.Huella)
            ? activo
            : prontos.MinBy(d => d.ValidoHasta)!;
        var fecha = FechasEnEspanol.Larga(elegido.ValidoHasta);
        var aviso = enJuego.Count > 1
            ? Formato.Aplicar(Textos.Certificados_AvisoVarios, elegido.Titular, fecha)
            : Formato.Aplicar(Textos.Certificados_AvisoUno, fecha);
        return $"{aviso} {Textos.Certificados_AvisoResto}";
    }
}
