// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Content;
using Android.Provider;

using Firmath.Core.Firma;
using Firmath.Presentation.Servicios;

using AndroidUri = Android.Net.Uri;
using Carpetas = Android.OS.Environment;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IGuardadoDeFirmados"/> de Android: lleva el firmado ya comprobado (en la caché) a
/// Archivos › FIRMATH › Firmados (Documents/FIRMATH/Firmados).
/// <list type="bullet">
/// <item>API 29+: MediaStore con RELATIVE_PATH e IS_PENDING, sin permisos.</item>
/// <item>API 24–28: esas columnas no existen. Ver <see cref="EnApiAntigua"/>.</item>
/// </list>
/// Devuelve la URI <c>content://</c> (o la ruta, en API 24–28) y el nombre final, que MediaStore puede haber cambiado.
/// </summary>
public sealed class GuardadoEnMediaStore : IGuardadoDeFirmados
{
    private const string Subcarpeta = "FIRMATH/Firmados";

    /// <summary>Cómo se guarda en API 24–28 (decisión pendiente del humano).</summary>
    public enum ModoEnApiAntigua
    {
        /// <summary>
        /// Opción recomendada (a): pedir WRITE_EXTERNAL_STORAGE (declarado con maxSdkVersion 28) solo en
        /// API 24–28, copiar con java.io.File a Documents/FIRMATH/Firmados y avisar al escáner de medios.
        /// </summary>
        PedirPermiso,

        /// <summary>Opción (c): carpeta privada de la app, sin permisos; se borra al desinstalar.</summary>
        CarpetaPrivada,
    }

    /// <summary>La opción elegida para API 24–28: para cambiarla basta con esta línea.</summary>
    public static ModoEnApiAntigua EnApiAntigua => ModoEnApiAntigua.PedirPermiso;

    private static Context Contexto => Android.App.Application.Context;

    /// <inheritdoc />
    public bool EnElTelefono => true;

    /// <inheritdoc />
    public async Task<FirmadoGuardado> GuardarAsync(string rutaDelFirmado)
    {
        ArgumentNullException.ThrowIfNull(rutaDelFirmado);
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                return EnMediaStore(rutaDelFirmado);
            }

            return await EnApiAntiguaAsync(rutaDelFirmado).ConfigureAwait(false);
        }
        catch (Exception ex) when (EsSinEspacio(ex))
        {
            return FirmadoGuardado.ConError(ErrorDeFirma.SinEspacio);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Java.IO.IOException or Java.Lang.SecurityException)
        {
            return FirmadoGuardado.ConError(ErrorDeFirma.SinPermisoParaGuardar);
        }
        finally
        {
            // El temporal de la caché ya no hace falta, haya ido bien o no.
            File.Delete(rutaDelFirmado);
        }
    }

    /// <summary>Disco lleno: ENOSPC llega como System.IO.IOException (FileStream) o Java.IO.IOException (MediaStore).</summary>
    private static bool EsSinEspacio(Exception ex) =>
        ex.Message.Contains("ENOSPC", StringComparison.Ordinal)
        || ex.Message.Contains("No space left on device", StringComparison.Ordinal);

    [System.Runtime.Versioning.SupportedOSPlatform("android29.0")]
    private static FirmadoGuardado EnMediaStore(string origen)
    {
        var cr = Contexto.ContentResolver!;
        // MediaProvider llamaría «(1)» al primer duplicado; FIRMATH lo llama «(2)», como en Windows, y elige él el nombre.
        var nombre = NombresDeFirmado.SinRepetir(Path.GetFileName(origen), candidato => ExisteEnMediaStore(cr, candidato));
        var valores = new ContentValues();
        valores.Put(MediaStore.IMediaColumns.DisplayName, nombre);
        valores.Put(MediaStore.IMediaColumns.MimeType, "application/pdf");
        valores.Put(MediaStore.IMediaColumns.RelativePath, $"{Carpetas.DirectoryDocuments}/{Subcarpeta}");
        valores.Put(MediaStore.IMediaColumns.IsPending, 1);
        var coleccion = MediaStore.Files.GetContentUri(MediaStore.VolumeExternalPrimary)!;
        var uri = cr.Insert(coleccion, valores) ?? throw new IOException("MediaStore no creó el archivo.");
        try
        {
            using (var salida = cr.OpenOutputStream(uri, "w") ?? throw new IOException("MediaStore no abrió el archivo."))
            using (var entrada = File.OpenRead(origen))
            {
                entrada.CopyTo(salida);
            }

            valores.Clear();
            valores.Put(MediaStore.IMediaColumns.IsPending, 0);
            cr.Update(uri, valores, null, null);
        }
        catch
        {
            // Sin filas pendientes huérfanas.
            cr.Delete(uri, null, null);
            throw;
        }

        // Se muestra el nombre real por si MediaProvider lo cambió igualmente (una carrera con otra app).
        return new FirmadoGuardado(uri.ToString()!, LeerNombre(cr, uri) ?? nombre, null);
    }

    private static async Task<FirmadoGuardado> EnApiAntiguaAsync(string origen)
    {
        string carpeta;
        if (EnApiAntigua == ModoEnApiAntigua.PedirPermiso)
        {
            var estado = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.StorageWrite>).ConfigureAwait(false);
            if (estado != PermissionStatus.Granted)
            {
                return FirmadoGuardado.ConError(ErrorDeFirma.SinPermisoParaGuardar);
            }

#pragma warning disable CA1422, CS0618 // Solo se usa en API 24–28, donde no está obsoleto.
            carpeta = Path.Combine(Carpetas.GetExternalStoragePublicDirectory(Carpetas.DirectoryDocuments)!.AbsolutePath, Subcarpeta);
#pragma warning restore CA1422, CS0618
        }
        else
        {
            carpeta = Path.Combine(Contexto.GetExternalFilesDir(Carpetas.DirectoryDocuments)!.AbsolutePath, Subcarpeta);
        }

        return await Task.Run(() =>
        {
            Directory.CreateDirectory(carpeta);
            var destino = SinSobrescribir(carpeta, Path.GetFileName(origen));
            File.Copy(origen, destino, overwrite: false);
            Android.Media.MediaScannerConnection.ScanFile(Contexto, [destino], ["application/pdf"], null);
            return new FirmadoGuardado(destino, Path.GetFileName(destino), null);
        }).ConfigureAwait(false);
    }

    private static string SinSobrescribir(string carpeta, string nombre) =>
        Path.Combine(carpeta, NombresDeFirmado.SinRepetir(nombre, candidato => File.Exists(Path.Combine(carpeta, candidato))));

    /// <summary>Si ya hay un archivo con ese nombre en Documents/FIRMATH/Firmados (en la colección de MediaStore de la app).</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("android29.0")]
    private static bool ExisteEnMediaStore(ContentResolver cr, string nombre)
    {
        var coleccion = MediaStore.Files.GetContentUri(MediaStore.VolumeExternalPrimary)!;
        var ruta = $"{Carpetas.DirectoryDocuments}/{Subcarpeta}";
        // MediaStore guarda RELATIVE_PATH con la barra final.
        using var cursor = cr.Query(
            coleccion,
            [IBaseColumns.Id],
            $"{MediaStore.IMediaColumns.DisplayName} = ? AND ({MediaStore.IMediaColumns.RelativePath} = ? OR {MediaStore.IMediaColumns.RelativePath} = ?)",
            [nombre, ruta + "/", ruta],
            null);
        return cursor is not null && cursor.Count > 0;
    }

    private static string? LeerNombre(ContentResolver cr, AndroidUri uri)
    {
        using var cursor = cr.Query(uri, [MediaStore.IMediaColumns.DisplayName], null, null, null);
        return cursor is not null && cursor.MoveToFirst() ? cursor.GetString(0) : null;
    }
}
