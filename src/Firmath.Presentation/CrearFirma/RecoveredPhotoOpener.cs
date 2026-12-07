// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.CrearFirma;

/// <summary>La foto de «Fotografiar mi firma» que llegó a la app después de que Android la reiniciara.</summary>
/// <param name="Path">La ruta de la foto.</param>
public sealed record RecoveredPhoto(string Path);

/// <summary>
/// En teléfonos con poca memoria, Android cierra FIRMATH mientras la app de cámara está abierta y le entrega la foto a
/// la app ya reiniciada, que arranca en la Mesa (#104). Esto la pasa por Recortar (#105) y abre Crear mi firma, en la
/// pestaña Imagen, con el recorte. Si el usuario cancela el recorte, se queda en la Mesa.
/// </summary>
public sealed class RecoveredPhotoOpener(INavigationService navigation, ImageCropRequest cropRequest)
{
    /// <summary>Recorta la foto recuperada y abre Crear mi firma con ella.</summary>
    public async Task OpenAsync(string path)
    {
        if (await cropRequest.RequestAsync(path).ConfigureAwait(true) is { } cropped)
        {
            await navigation.NavigateTo<CrearFirmaViewModel>(new RecoveredPhoto(cropped)).ConfigureAwait(true);
        }
    }
}
