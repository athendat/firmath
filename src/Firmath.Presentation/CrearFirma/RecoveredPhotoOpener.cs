// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.CrearFirma;

/// <summary>La foto de «Fotografiar mi firma» que llegó a la app después de que Android la reiniciara.</summary>
/// <param name="Path">La ruta de la foto.</param>
public sealed record RecoveredPhoto(string Path);

/// <summary>
/// En teléfonos con poca memoria, Android cierra FIRMATH mientras la app de cámara está abierta y le entrega la foto a
/// la app ya reiniciada, que arranca en la Mesa. Esto la lleva a Crear mi firma, en la pestaña Imagen, con esa foto
/// (#104).
/// </summary>
public sealed class RecoveredPhotoOpener(INavigationService navigation)
{
    /// <summary>Abre Crear mi firma con la foto recuperada.</summary>
    public Task OpenAsync(string path) => navigation.NavigateTo<CrearFirmaViewModel>(new RecoveredPhoto(path));
}
