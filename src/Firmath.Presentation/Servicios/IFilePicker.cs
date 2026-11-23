// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>Selectores de archivos y carpetas de la plataforma. Devuelven <see langword="null"/> si el usuario cancela.</summary>
public interface IFilePicker
{
    /// <summary>Elige un PDF.</summary>
    Task<string?> ElegirPdfAsync();

    /// <summary>Elige un certificado .p12 o .pfx.</summary>
    Task<string?> ElegirCertificadoAsync();

    /// <summary>Elige la carpeta donde guardar el firmado.</summary>
    Task<string?> ElegirCarpetaAsync();
}
