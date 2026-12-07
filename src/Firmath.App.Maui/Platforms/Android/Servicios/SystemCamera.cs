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
/// <para>
/// La foto se escribe en su propia carpeta de la caché a través del FileProvider de MAUI
/// (<c>&lt;paquete&gt;.fileProvider</c>, que cubre toda la caché). En teléfonos con poca memoria, Android cierra
/// FIRMATH mientras la cámara está abierta y entrega el resultado a la app reiniciada: por eso la ruta pendiente se
/// guarda en las preferencias y la carpeta no se borra al arrancar; <see cref="OnActivityResult"/> devuelve entonces la
/// foto recuperada para abrirla en Crear mi firma.
/// </para>
/// </summary>
public sealed class SystemCamera : ICamera
{
    // Código propio de la petición: llega de vuelta en OnActivityResult.
    private const int PhotoRequestCode = 0x4F70;
    private const string PendingPhotoKey = "firmath.camera.pending_photo";

    private static TaskCompletionSource<bool>? _pending;

    private static string PhotoFolder => Path.Combine(FileSystem.CacheDirectory, "camara");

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

        // Una foto cada vez: las anteriores ya se leyeron.
        if (Directory.Exists(PhotoFolder))
        {
            Directory.Delete(PhotoFolder, recursive: true);
        }

        Directory.CreateDirectory(PhotoFolder);
        var path = Path.Combine(PhotoFolder, $"{Guid.NewGuid():N}_foto.jpg");
        var uri = FileProvider.GetUriForFile(activity, $"{activity.PackageName}.fileProvider", new Java.IO.File(path));
        intent.PutExtra(MediaStore.ExtraOutput, uri);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission);

        _pending?.TrySetResult(false);
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = pending;
        Preferences.Default.Set(PendingPhotoKey, path);
        activity.StartActivityForResult(intent, PhotoRequestCode);

        var taken = await pending.Task.ConfigureAwait(true);
        Preferences.Default.Remove(PendingPhotoKey);
        return taken && HasContent(path) ? path : null;
    }

    /// <summary>
    /// Lo llama el ciclo de vida de la actividad (MauiProgram) con cada resultado. Si nadie espera la foto porque Android
    /// reinició la app mientras la cámara estaba abierta, devuelve la ruta de la foto recuperada; si no, <see langword="null"/>.
    /// </summary>
    public static string? OnActivityResult(int requestCode, Result resultCode)
    {
        if (requestCode != PhotoRequestCode)
        {
            return null;
        }

        var pending = _pending;
        _pending = null;
        if (pending is not null)
        {
            pending.TrySetResult(resultCode == Result.Ok);
            return null;
        }

        var path = Preferences.Default.Get(PendingPhotoKey, string.Empty);
        Preferences.Default.Remove(PendingPhotoKey);
        return resultCode == Result.Ok && HasContent(path) ? path : null;
    }

    private static bool HasContent(string path) =>
        path.Length > 0 && File.Exists(path) && new FileInfo(path).Length > 0;
}
