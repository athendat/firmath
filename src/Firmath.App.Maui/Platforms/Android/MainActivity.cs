// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.App;
using Android.Content;
using Android.Content.PM;

namespace Firmath.App.Maui;

// FIRMATH es destino de Compartir y de Abrir con para PDF y .p12/.pfx.
// application/octet-stream va incluido porque WhatsApp y el correo envían así los .p12 (decisión pendiente del
// humano, opción recomendada): FIRMATH aparece al compartir cualquier binario y ArchivosRecibidos lo clasifica por
// su contenido. Para quitarlo basta con borrarlo de TiposAceptados.
// SingleTask: un segundo Compartir con la app abierta llega por OnNewIntent, sin otra instancia.
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter(
    [Intent.ActionSend],
    Categories = [Intent.CategoryDefault],
    DataMimeTypes = [TiposAceptados.Pdf, TiposAceptados.Pkcs12, TiposAceptados.Pkcs12Alternativo, TiposAceptados.Pkcs12Certificado, TiposAceptados.Binario])]
[IntentFilter(
    [Intent.ActionView],
    Categories = [Intent.CategoryDefault],
    DataSchemes = ["content", "file"],
    DataMimeTypes = [TiposAceptados.Pdf, TiposAceptados.Pkcs12, TiposAceptados.Pkcs12Alternativo, TiposAceptados.Pkcs12Certificado, TiposAceptados.Binario])]
public class MainActivity : MauiAppCompatActivity
{
}

/// <summary>Los tipos MIME que FIRMATH acepta como destino de Compartir.</summary>
internal static class TiposAceptados
{
    public const string Pdf = "application/pdf";
    public const string Pkcs12 = "application/x-pkcs12";
    public const string Pkcs12Alternativo = "application/pkcs12";
    public const string Pkcs12Certificado = "application/x-pkcs12-certificate";
    public const string Binario = "application/octet-stream";
}
