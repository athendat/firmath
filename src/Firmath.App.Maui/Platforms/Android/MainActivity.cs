// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Runtime;
using Android.OS;

using AndroidSplash = AndroidX.Core.SplashScreen.SplashScreen;

using Firmath.Presentation.Inicio;

namespace Firmath.App.Maui;

// FIRMATH es destino de Compartir y de Abrir con para PDF y .p12/.pfx.
// application/octet-stream va incluido porque WhatsApp y el correo envían así los .p12 (decisión pendiente del
// humano, opción recomendada): FIRMATH aparece al compartir cualquier binario y ArchivosRecibidos lo clasifica por
// su contenido. Para quitarlo basta con borrarlo de TiposAceptados.
// SingleTask: un segundo Compartir con la app abierta llega por OnNewIntent, sin otra instancia.
[Activity(
    Theme = "@style/Firmath.SplashTheme",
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
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // El splash es el del sistema (sin pantalla propia): fondo papel, símbolo y, en Android 12 o posterior, el crédito de
        // ATHENDAT. AndroidX SplashScreen lo mantiene el mínimo del modelo de arranque de Presentation, para que no parpadee.
        // Va antes de base.OnCreate: ahí el tema pasa de Firmath.SplashTheme al de la app.
        var inicio = System.Diagnostics.Stopwatch.StartNew();
        InstalarSplash(this).SetKeepOnScreenCondition(new CondicionDelSplash(() => inicio.Elapsed < SplashDeArranque.Minimo));
        base.OnCreate(savedInstanceState);
    }

    // El enlace de Xamarin no expone el SplashScreen.installSplashScreen estático (solo la clase Companion, sin instancia),
    // así que se llama por JNI.
    private static AndroidSplash InstalarSplash(Activity actividad)
    {
        // FindClass devuelve una referencia global de Xamarin: no se libera aquí.
        var clase = JNIEnv.FindClass("androidx/core/splashscreen/SplashScreen");
        var metodo = JNIEnv.GetStaticMethodID(clase, "installSplashScreen", "(Landroid/app/Activity;)Landroidx/core/splashscreen/SplashScreen;");
        var resultado = JNIEnv.CallStaticObjectMethod(clase, metodo, new JValue(actividad));
        return Java.Lang.Object.GetObject<AndroidSplash>(resultado, JniHandleOwnership.TransferLocalRef)!;
    }

    private sealed class CondicionDelSplash(Func<bool> mantener) : Java.Lang.Object, AndroidSplash.IKeepOnScreenCondition
    {
        public bool ShouldKeepOnScreen() => mantener();
    }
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
