// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Navegacion;

/// <summary>
/// Un destino de primer nivel: los que la barra lateral de Windows lleva siempre a la vista (ADR 0004). Las demás
/// pantallas (configuración inicial y flujo de firma) no lo son.
/// </summary>
public enum DestinoPrincipal
{
    /// <summary>La Mesa, donde se abre el PDF para firmarlo. Es la sección inicial.</summary>
    Firmar,

    /// <summary>Verificar un PDF firmado.</summary>
    Verificar,

    /// <summary>Mis certificados.</summary>
    MisCertificados,

    /// <summary>Ajustes.</summary>
    Ajustes,
}
