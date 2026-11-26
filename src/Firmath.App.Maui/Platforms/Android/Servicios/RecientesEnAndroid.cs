// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Content;

using Firmath.Presentation.Recientes;

using AndroidUri = Android.Net.Uri;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="IRecentDocumentsStore"/> de Android: guarda la lista en un JSON (<see cref="ArchivoDeRecientes"/>) y, por cada
/// reciente que entra o sale, conserva o suelta el permiso persistente de lectura sobre su URI. Los firmados los crea la app
/// en MediaStore y puede leerlos sin permiso, así que tomarlo es una garantía extra y no hace falta que prospere: para una
/// URI sin concesión que se pueda hacer persistente, Android lanza SecurityException y se ignora.
/// </summary>
public sealed class RecientesEnAndroid(ArchivoDeRecientes archivo) : IRecentDocumentsStore
{
    /// <inheritdoc />
    public IReadOnlyList<RecienteDeFirmado> Leer() => archivo.Leer();

    /// <inheritdoc />
    public void Guardar(IReadOnlyList<RecienteDeFirmado> recientes)
    {
        ArgumentNullException.ThrowIfNull(recientes);
        var antes = archivo.Leer().Select(r => r.Ruta).ToHashSet(StringComparer.Ordinal);
        archivo.Guardar(recientes);
        var despues = recientes.Select(r => r.Ruta).ToHashSet(StringComparer.Ordinal);
        foreach (var uri in despues.Except(antes).Where(EsUri))
        {
            Intentar(resolver => resolver.TakePersistableUriPermission(AndroidUri.Parse(uri)!, ActivityFlags.GrantReadUriPermission));
        }

        foreach (var uri in antes.Except(despues).Where(EsUri))
        {
            Intentar(resolver => resolver.ReleasePersistableUriPermission(AndroidUri.Parse(uri)!, ActivityFlags.GrantReadUriPermission));
        }
    }

    private static bool EsUri(string ruta) => ruta.StartsWith("content://", StringComparison.Ordinal);

    private static void Intentar(Action<ContentResolver> accion)
    {
        try
        {
            accion(Android.App.Application.Context.ContentResolver!);
        }
        catch (Java.Lang.Exception)
        {
            // SecurityException (la URI no admite permisos persistentes) o IllegalArgumentException: la lectura sigue
            // funcionando por ser la app la propietaria del archivo.
        }
    }
}
