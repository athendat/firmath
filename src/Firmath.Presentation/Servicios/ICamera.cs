// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>
/// La cámara del dispositivo, para «Fotografiar mi firma» (solo en Android). Devuelve la ruta de la foto, o
/// <see langword="null"/> si el usuario cancela o no hay cámara. Puede lanzar una excepción si la cámara falla: quien la
/// usa la muestra en la pantalla (#104).
/// </summary>
public interface ICamera
{
    /// <summary>Hace una foto con la cámara del sistema y devuelve la ruta del archivo.</summary>
    Task<string?> TakePhotoAsync();
}
