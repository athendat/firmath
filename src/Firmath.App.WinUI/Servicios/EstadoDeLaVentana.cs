// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Runtime.InteropServices;

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Ventana;

using Microsoft.UI;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// Lleva a WinUI el estado de la ventana: lo coloca al abrir y lo guarda al cerrar. La decisión (qué hacer según lo guardado y
/// los monitores) está en <see cref="PlanDeVentana"/>, y la conversión entre píxeles y DIP en <see cref="MonitorEnDip"/>; aquí
/// solo se obtienen los monitores y su escala. El estado de la ventana nunca impide arrancar ni cerrar la app.
/// </summary>
internal static partial class EstadoDeLaVentana
{
    private const double DpiBase = 96.0;

    /// <summary>
    /// Coloca la ventana según lo guardado. La primera vez, si el rectángulo ya no cae en ningún monitor visible, o si algo
    /// falla, abre maximizada en el monitor principal.
    /// </summary>
    public static void Aplicar(AppWindow ventana, EstadoDeVentana? guardado)
    {
        if (ColocarSegunGuardado(ventana, guardado))
        {
            return;
        }

        LlevarAlMonitorPrincipal(ventana);
        try
        {
            if (ventana.Presenter is OverlappedPresenter presentador)
            {
                presentador.Maximize();
            }
        }
#pragma warning disable CA1031 // Si no se puede maximizar, la ventana abre como esté: nunca impide el arranque.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }

    /// <summary>Pone la ventana en el área de trabajo del monitor principal, para que se maximice allí.</summary>
    private static void LlevarAlMonitorPrincipal(AppWindow ventana)
    {
        try
        {
            var trabajo = DisplayArea.Primary.WorkArea;
            ventana.Move(new PointInt32(trabajo.X, trabajo.Y));
        }
#pragma warning disable CA1031 // Sin monitor principal, se maximiza donde esté la ventana.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }

    /// <summary>El estado actual de la ventana, o <c>null</c> si está minimizada o no se puede leer (no cambia lo guardado).</summary>
    public static EstadoDeVentana? Leer(AppWindow ventana)
    {
        try
        {
            return LeerEstado(ventana);
        }
#pragma warning disable CA1031 // Un fallo al leer el estado de la ventana no debe impedir cerrar la app.
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }

    /// <summary>Guarda el estado de la ventana en los ajustes del usuario. Cualquier fallo se ignora: no impide cerrar la app.</summary>
    public static void Guardar(ISettingsStore almacen, string carpetaPorDefecto, EstadoDeVentana? estado)
    {
        if (estado is null)
        {
            return;
        }

        // Aquí se usa Cargar y no CargarOPredeterminados: si la lectura falla, los predeterminados se guardarían encima de los
        // ajustes reales. Por eso el catch de abajo no guarda nada en ese caso.
        try
        {
            almacen.Guardar(almacen.Cargar(carpetaPorDefecto) with { Ventana = estado });
        }
#pragma warning disable CA1031 // Se pierde solo el recuerdo de la ventana; abre maximizada la próxima vez.
        catch (Exception)
#pragma warning restore CA1031
        {
        }
    }

    /// <summary>Devuelve <c>true</c> si colocó la ventana según lo guardado; <c>false</c> si debe maximizarse.</summary>
    private static bool ColocarSegunGuardado(AppWindow ventana, EstadoDeVentana? guardado)
    {
        try
        {
            var monitores = Monitores();
            if (monitores.Count == 0)
            {
                return false;
            }

            var plan = PlanDeVentana.Decidir(guardado, monitores.Select(m => m.Area).ToList());
            if (plan.Rectangulo is not { } r)
            {
                return false;
            }

            var monitor = monitores.MaxBy(m => MonitorEnDip.Solape(m.Area, r)).Conversion;
            var px = monitor.APixeles(r);
            ventana.MoveAndResize(new RectInt32(
                (int)Math.Round(px.X), (int)Math.Round(px.Y), (int)Math.Round(px.Ancho), (int)Math.Round(px.Alto)));
            return true;
        }
#pragma warning disable CA1031 // Ante cualquier fallo con los monitores, la ventana abre maximizada en vez de impedir el arranque.
        catch (Exception)
#pragma warning restore CA1031
        {
            return false;
        }
    }

    private static EstadoDeVentana? LeerEstado(AppWindow ventana)
    {
        if (ventana.Presenter is not OverlappedPresenter presentador || presentador.State == OverlappedPresenterState.Minimized)
        {
            return null;
        }

        if (presentador.State == OverlappedPresenterState.Maximized)
        {
            return new EstadoDeVentana(Maximizada: true, null);
        }

        // Se convierte con el monitor donde está la ventana, anclado en su origen.
        var monitor = ConversionDe(DisplayArea.GetFromWindowId(ventana.Id, DisplayAreaFallback.Nearest));
        var enPx = new Rectangulo(ventana.Position.X, ventana.Position.Y, ventana.Size.Width, ventana.Size.Height);
        return new EstadoDeVentana(false, monitor.ADip(enPx));
    }

    /// <summary>Áreas de trabajo de cada monitor en DIP, junto con la conversión de ese monitor.</summary>
    private static List<(Rectangulo Area, MonitorEnDip Conversion)> Monitores()
    {
        var lista = new List<(Rectangulo, MonitorEnDip)>();

        // DisplayArea.FindAll() no se usa: su vector no lo sabe leer la proyección de C# (CsWinRT lanza al crear el contenedor).
        foreach (var area in AreasDeMonitores())
        {
            var conversion = ConversionDe(area);
            var trabajo = area.WorkArea;
            lista.Add((conversion.ADip(new Rectangulo(trabajo.X, trabajo.Y, trabajo.Width, trabajo.Height)), conversion));
        }

        return lista;
    }

    /// <summary>Un DisplayArea por monitor, con los HMONITOR de Win32 (EnumDisplayMonitors) y <c>GetFromDisplayId</c>.</summary>
    private static List<DisplayArea> AreasDeMonitores()
    {
        var areas = new List<DisplayArea>();
        foreach (var hmonitor in HMonitores())
        {
            areas.Add(DisplayArea.GetFromDisplayId(Win32Interop.GetDisplayIdFromMonitor(hmonitor)));
        }

        return areas;
    }

    /// <summary>Los HMONITOR de todos los monitores. El callback los apila en <see cref="_hmonitores"/>, que solo vive durante la llamada.</summary>
    private static unsafe List<nint> HMonitores()
    {
        _hmonitores = [];
        try
        {
            // Si la enumeración falla, la lista queda vacía y la ventana se maximiza (como con cualquier otro fallo).
            return EnumDisplayMonitors(0, 0, &AlEnumerarMonitor, 0) != 0 ? _hmonitores : [];
        }
        finally
        {
            _hmonitores = null;
        }
    }

    // Solo se usa en el hilo de interfaz, durante HMonitores().
    private static List<nint>? _hmonitores;

    /// <summary>Callback de EnumDisplayMonitors (MONITORENUMPROC): guarda cada HMONITOR y sigue enumerando.</summary>
    [UnmanagedCallersOnly]
    private static int AlEnumerarMonitor(nint hmonitor, nint hdc, nint rectangulo, nint datos)
    {
        _hmonitores?.Add(hmonitor);
        return 1;
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int EnumDisplayMonitors(
        nint hdc, nint rectanguloDeRecorte, delegate* unmanaged<nint, nint, nint, nint, int> callback, nint datos);

    private static MonitorEnDip ConversionDe(DisplayArea area) => new(
        area.OuterBounds.X, area.OuterBounds.Y, EscalaDelMonitor(Win32Interop.GetMonitorFromDisplayId(area.DisplayId)));

    private static double EscalaDelMonitor(nint monitor) =>
        GetDpiForMonitor(monitor, 0, out var dpiX, out _) == 0 ? dpiX / DpiBase : 1.0;

    [LibraryImport("shcore.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetDpiForMonitor(nint monitor, int tipo, out uint dpiX, out uint dpiY);
}
