// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.App;
using Android.Content;
using Android.Provider;

using Firmath.Presentation.Servicios;

using FileProvider = AndroidX.Core.Content.FileProvider;
using Path = System.IO.Path;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="ICamera"/> con la app de cámara del teléfono (<c>ACTION_IMAGE_CAPTURE</c>). FIRMATH no declara el permiso
/// CAMERA, así que Android deja abrir la cámara del sistema sin pedirlo. <c>MediaPicker.CapturePhotoAsync</c> de MAUI,
/// en cambio, exige ese permiso declarado y, sin él, lanzaba una excepción que cerraba la app (#104).
/// La foto se escribe en la caché (la misma carpeta que las copias del selector, que se borra al arrancar) a través del
/// FileProvider de MAUI (<c>&lt;paquete&gt;.fileProvider</c>, que cubre toda la caché).
/// </summary>
public sealed class SystemCamera : ICamera
{
    // Código propio de la petición: llega de vuelta en OnActivityResult.
    private const int PhotoRequestCode = 0x4F70;

    private static TaskCompletionSource<bool>? _pending;

    /// <inheritdoc />
    public async Task<string?> TakePhotoAsync()
    {
        var activity = Platform.CurrentActivity;
        if (activity?.PackageManager is not { } packages)
        {
            return null;
        }

        var intent = new Intent(MediaStore.ActionImageCapture);
        if (intent.ResolveActivity(packages) is null)
        {
            return null; // Sin app de cámara.
        }

        var folder = Path.Combine(FileSystem.CacheDirectory, SelectorDeImagenesEnAndroid.CopiasDelSelector);
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{Guid.NewGuid():N}_foto.jpg");
        var uri = FileProvider.GetUriForFile(activity, $"{activity.PackageName}.fileProvider", new Java.IO.File(path));
        intent.PutExtra(MediaStore.ExtraOutput, uri);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission);

        _pending?.TrySetResult(false);
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = pending;
        activity.StartActivityForResult(intent, PhotoRequestCode);

        var taken = await pending.Task.ConfigureAwait(true);
        return taken && File.Exists(path) && new FileInfo(path).Length > 0 ? path : null;
    }

    /// <summary>Lo llama el ciclo de vida de la actividad (MauiProgram) con cada resultado.</summary>
    public static void OnActivityResult(int requestCode, Result resultCode)
    {
        if (requestCode != PhotoRequestCode)
        {
            return;
        }

        var pending = _pending;
        _pending = null;
        pending?.TrySetResult(resultCode == Result.Ok);
    }
}
