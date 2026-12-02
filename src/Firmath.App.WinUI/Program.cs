// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Runtime.InteropServices;

using Firmath.App.WinUI.Servicios;
using Firmath.Windows.Common;

using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

using Windows.ApplicationModel.Activation;
using Windows.Storage;

namespace Firmath.App.WinUI;

/// <summary>
/// Punto de entrada propio (DISABLE_XAML_GENERATED_MAIN) para que FIRMATH sea de instancia única: si ya hay una
/// ventana abierta, la activación (por ejemplo, «Firmar con FIRMATH» desde el Explorador) se le redirige y esta
/// instancia termina sin abrir otra ventana.
/// </summary>
public static partial class Program
{
    private const string Clave = "FIRMATH";

    /// <summary>Los archivos que llegan del Explorador, a esta instancia o redirigidos desde otras.</summary>
    internal static IntegracionConElExplorador Explorador { get; } = new(new DespachadorDeLaVentana());

    [STAThread]
    private static int Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        var activacion = AppInstance.GetCurrent().GetActivatedEventArgs();
        var principal = AppInstance.FindOrRegisterForKey(Clave);
        if (!principal.IsCurrent)
        {
            Redirigir(activacion, principal);
            return 0;
        }

        principal.Activated += (_, redirigida) =>
        {
            // Llega en un hilo que no es el de la interfaz.
            Recibir(redirigida);
            TraerAlFrente();
        };
        Recibir(activacion);

        Application.Start(parametros =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App();
        });
        return 0;
    }

    /// <summary>Pasa el archivo de la activación, si lo trae, a la integración con el Explorador.</summary>
    private static void Recibir(AppActivationArguments activacion)
    {
        switch (activacion.Kind)
        {
            // El comando del menú moderno y el verbo clásico: --firmar "ruta".
            case ExtendedActivationKind.Launch when activacion.Data is ILaunchActivatedEventArgs lanzamiento:
                Explorador.RecibirArgumentos(lanzamiento.Arguments);
                break;

            // «Abrir con», o el verbo clásico si Windows lo entrega como activación de archivo.
            case ExtendedActivationKind.File when activacion.Data is IFileActivatedEventArgs archivo
                && archivo.Files is [IStorageItem { Path: { Length: > 0 } ruta }, ..]:
                Explorador.RecibirArchivo(ruta);
                break;
        }
    }

    /// <summary>La ventana existente pasa al frente (y se restaura si estaba minimizada).</summary>
    private static void TraerAlFrente()
    {
        if (App.DispatcherQueue is not { } cola)
        {
            return;
        }

        cola.TryEnqueue(() =>
        {
            if (App.Window is not { } ventana)
            {
                return;
            }

            if (ventana.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presentador)
            {
                presentador.Restore();
            }

            ventana.Activate();
        });
    }

    /// <summary>
    /// Redirige la activación a la instancia principal. La espera de .NET en un hilo STA bombea los mensajes COM
    /// mientras RedirectActivationToAsync se completa en otro hilo.
    /// </summary>
    private static void Redirigir(AppActivationArguments activacion, AppInstance principal)
    {
        // Esta instancia la abrió el usuario y tiene el primer plano: se lo cede a la ventana existente.
        _ = AllowSetForegroundWindow(principal.ProcessId);
        Task.Run(async () => await principal.RedirectActivationToAsync(activacion)).Wait();
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(uint idDelProceso);
}
