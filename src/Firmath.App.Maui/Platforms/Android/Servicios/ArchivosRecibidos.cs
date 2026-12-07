// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.App;
using Android.Content;
using Android.Provider;

using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Inicio;

using AndroidUri = Android.Net.Uri;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// FIRMATH como destino de Compartir (ACTION_SEND) y de Abrir con (ACTION_VIEW), para PDF y .p12/.pfx.
/// El archivo se copia enseguida a la caché, porque el permiso de lectura es temporal, y se entrega a
/// RecibirArchivo, la entrada única para los archivos recibidos, que lo clasifica por su contenido. Si la copia falla,
/// se entrega ese fallo para que la Mesa lo explique. En un arranque en frío la Mesa aún no existe: se guarda como pendiente.
/// </summary>
public sealed class ArchivosRecibidos(RecibirArchivo recibirArchivo, RecoveredPhotoOpener photoOpener)
{
    private const string Procesado = "firmath.procesado";
    private const string Etiqueta = "FIRMATH";

    // Carpeta de copias del FilePicker de MAUI (FileSystemUtils.android.cs).
    private const string CopiasDelSelector = "2203693cc04e0be7f4f024d5f9499e13";

    private static string CarpetaDeRecibidos => Path.Combine(FileSystem.CacheDirectory, "recibidos");

    private readonly object _cerrojo = new();
    private Func<Task>? _pendiente;
    private bool _mesaLista;

    /// <summary>Recoge el archivo del intent, si lo trae. Lo llaman OnCreate y OnNewIntent de la actividad.</summary>
    public void Recibir(Activity actividad, Intent? intent)
    {
        if (intent is null || intent.GetBooleanExtra(Procesado, false) || UriDe(intent) is not { } uri)
        {
            return;
        }

        // Que una recreación de la actividad no lo procese otra vez.
        intent.PutExtra(Procesado, true);
        // Solo la acción, el tipo y el proveedor: ni el nombre ni la ruta del archivo van al registro.
        Android.Util.Log.Info(Etiqueta, $"Archivo recibido: {intent.Action}, {intent.Type ?? "sin tipo"}, {uri.Scheme}://{uri.Authority}");
        string ruta;
        try
        {
            ruta = CopiarALaCache(actividad.ContentResolver!, uri);
        }
        catch (Exception ex) when (ex is IOException or Java.Lang.Exception)
        {
            // Sin permiso o archivo desaparecido: la Mesa lo explica con una salida para elegir el archivo.
            Android.Util.Log.Warn(Etiqueta, $"No se pudo copiar el archivo recibido: {ex.GetType().Name}: {ex.Message}");
            Entregar(recibirArchivo.NoSePudoLeerAsync, legible: false);
            return;
        }

        Entregar(() => recibirArchivo.RecibirAsync(ruta), legible: true);
    }

    /// <summary>
    /// La foto de «Fotografiar mi firma» que llegó después de que Android reiniciara la app: se abre en Crear mi firma
    /// en cuanto la Mesa esté lista (#104).
    /// </summary>
    public void ReceivePhoto(string path) => Entregar(() => photoOpener.OpenAsync(path), legible: true);

    /// <summary>La navegación ya mostró la Mesa: entrega lo que llegó durante el arranque.</summary>
    public void MesaLista()
    {
        Func<Task>? pendiente;
        lock (_cerrojo)
        {
            _mesaLista = true;
            pendiente = _pendiente;
            _pendiente = null;
        }

        if (pendiente is not null)
        {
            Entregar(pendiente, legible: true);
        }
    }

    /// <summary>Borra las copias de archivos recibidos y elegidos de sesiones anteriores (pueden contener un .p12).</summary>
    public static void LimpiarCopias()
    {
        foreach (var carpeta in new[] { CarpetaDeRecibidos, Path.Combine(FileSystem.CacheDirectory, CopiasDelSelector), Path.Combine(FileSystem.CacheDirectory, "firmando"), AndroidImageCropper.Folder })
        {
            try
            {
                if (Directory.Exists(carpeta))
                {
                    Directory.Delete(carpeta, recursive: true);
                }
            }
            catch (IOException)
            {
                // Se intentará en el próximo arranque.
            }
        }
    }

    /// <summary>
    /// Lleva la acción al hilo principal o, si la Mesa aún no está lista, la guarda como pendiente. Un fallo (no legible)
    /// no sustituye a un archivo legible que ya esté pendiente: el arranque abre el que sí se pudo copiar.
    /// </summary>
    private void Entregar(Func<Task> accion, bool legible)
    {
        lock (_cerrojo)
        {
            if (!_mesaLista)
            {
                if (legible || _pendiente is null)
                {
                    _pendiente = accion;
                }

                return;
            }
        }

        MainThread.BeginInvokeOnMainThread(async () => await accion().ConfigureAwait(true));
    }

    private static AndroidUri? UriDe(Intent intent) => intent.Action switch
    {
        Intent.ActionSend => ExtraStream(intent) ?? intent.ClipData?.GetItemAt(0)?.Uri,
        Intent.ActionView => intent.Data,
        _ => null,
    };

    private static AndroidUri? ExtraStream(Intent intent) =>
        OperatingSystem.IsAndroidVersionAtLeast(33)
            ? intent.GetParcelableExtra(Intent.ExtraStream, Java.Lang.Class.FromType(typeof(AndroidUri))) as AndroidUri
#pragma warning disable CA1422 // Obsoleto solo desde API 33.
            : intent.GetParcelableExtra(Intent.ExtraStream) as AndroidUri;
#pragma warning restore CA1422

    internal static string CopiarALaCache(ContentResolver resolver, AndroidUri uri)
    {
        var carpeta = Path.Combine(CarpetaDeRecibidos, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        var ruta = Path.Combine(carpeta, NombreVisible(resolver, uri));
        using var entrada = resolver.OpenInputStream(uri) ?? throw new IOException("No se pudo leer el archivo compartido.");
        using var salida = File.Create(ruta);
        entrada.CopyTo(salida);
        return ruta;
    }

    private static string NombreVisible(ContentResolver resolver, AndroidUri uri)
    {
        string? nombre = null;
        using (var cursor = resolver.Query(uri, [IOpenableColumns.DisplayName], null, null, null))
        {
            if (cursor is not null && cursor.MoveToFirst())
            {
                nombre = cursor.GetString(0);
            }
        }

        nombre = Path.GetFileName(nombre ?? uri.LastPathSegment ?? string.Empty);
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            nombre = nombre.Replace(c, '_');
        }

        return string.IsNullOrWhiteSpace(nombre) ? "documento" : nombre;
    }
}
