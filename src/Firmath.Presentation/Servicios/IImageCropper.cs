// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.CrearFirma;

namespace Firmath.Presentation.Servicios;

/// <summary>
/// El recorte de la imagen de la firma (#105), solo donde la plataforma lo registra (Android). Sin él, la foto o la
/// imagen elegida pasan directamente a Crear mi firma.
/// </summary>
public interface IImageCropper
{
    /// <summary>
    /// Prepara la imagen para recortarla: una copia derecha (con la orientación EXIF aplicada) y de un tamaño razonable.
    /// Devuelve su ruta; lanza una excepción si la imagen no se puede leer.
    /// </summary>
    Task<string> PrepareAsync(string path);

    /// <summary>Recorta la imagen preparada al recuadro y devuelve la ruta del PNG resultante.</summary>
    Task<string> CropAsync(string path, CropArea area);
}
