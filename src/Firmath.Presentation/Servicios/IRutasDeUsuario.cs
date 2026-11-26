// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>Carpetas del usuario que depende de la plataforma.</summary>
public interface IRutasDeUsuario
{
    /// <summary>La carpeta donde se guardan los firmados por defecto (FIRMATH\Firmados en la carpeta del usuario en Windows).</summary>
    string CarpetaDeFirmados { get; }
}
