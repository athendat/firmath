// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.Content;

using Firmath.Presentation.Servicios;

using AndroidUri = Android.Net.Uri;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// Compartir y abrir el firmado. Con una URI <c>content://</c> de MediaStore (API 29+) se usa un Intent
/// nativo, porque Share y Launcher de MAUI solo aceptan rutas. Con una ruta (API 24–28) se usan los de MAUI,
/// que la exponen con su FileProvider.
/// </summary>
public sealed class ArchivosEnAndroid : IShareService, ILanzadorDeArchivos
{
    private const string Pdf = "application/pdf";

    /// <inheritdoc />
    public Task CompartirAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        if (!EsUri(ruta))
        {
            return Share.Default.RequestAsync(new ShareFileRequest { File = new ShareFile(ruta, Pdf) });
        }

        var enviar = new Intent(Intent.ActionSend)
            .SetType(Pdf)
            .PutExtra(Intent.ExtraStream, AndroidUri.Parse(ruta))
            .AddFlags(ActivityFlags.GrantReadUriPermission);
        Lanzar(Intent.CreateChooser(enviar, (string?)null)!);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task AbrirAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        if (!EsUri(ruta))
        {
            return Launcher.Default.OpenAsync(new OpenFileRequest { File = new ReadOnlyFile(ruta, Pdf) });
        }

        var ver = new Intent(Intent.ActionView)
            .SetDataAndType(AndroidUri.Parse(ruta), Pdf)
            .AddFlags(ActivityFlags.GrantReadUriPermission);
        Lanzar(ver);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task MostrarEnCarpetaAsync(string ruta) => AbrirAsync(ruta);

    private static bool EsUri(string ruta) => ruta.StartsWith("content://", StringComparison.Ordinal);

    private static void Lanzar(Intent intent)
    {
        var actividad = Platform.CurrentActivity;
        if (actividad is null)
        {
            intent.AddFlags(ActivityFlags.NewTask);
            Android.App.Application.Context.StartActivity(intent);
            return;
        }

        try
        {
            actividad.StartActivity(intent);
        }
        catch (ActivityNotFoundException)
        {
            // No hay ninguna app que abra PDF: no se hace nada (el firmado sigue en Archivos).
        }
    }
}
