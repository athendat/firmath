// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Navegacion;

/// <summary>Los textos de la barra lateral de Windows: su nombre accesible y el de cada destino.</summary>
public static class TextosDeLaBarra
{
    /// <summary>Cómo se anuncia la barra en el lector de pantalla: la navegación entre secciones.</summary>
    public static string Secciones => Textos.Barra_Secciones;

    /// <summary>El nombre de <paramref name="destino"/> en la barra.</summary>
    public static string De(DestinoPrincipal destino) => destino switch
    {
        DestinoPrincipal.Firmar => Textos.Barra_Firmar,
        DestinoPrincipal.Verificar => Textos.Barra_Verificar,
        DestinoPrincipal.MisCertificados => Textos.Barra_MisCertificados,
        DestinoPrincipal.Ajustes => Textos.Barra_Ajustes,
        _ => throw new ArgumentOutOfRangeException(nameof(destino)),
    };
}
