using System.Runtime.InteropServices;

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Ventana;

using Microsoft.UI;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// Lleva a WinUI el estado de la ventana: lo coloca al abrir y lo guarda al cerrar. La decisión (qué hacer según lo guardado y
/// los monitores) está en <see cref="PlanDeVentana"/>; aquí solo se convierte entre píxeles y DIP.
/// </summary>
internal static partial class EstadoDeLaVentana
{
    private const double DpiBase = 96.0;

    /// <summary>Coloca la ventana según lo guardado: maximizada la primera vez o si el rectángulo ya no cae en un monitor.</summary>
    public static void Aplicar(AppWindow ventana, EstadoDeVentana? guardado)
    {
        var monitores = Monitores();
        var plan = PlanDeVentana.Decidir(guardado, monitores.Select(m => m.Dip).ToList());

        if (plan.Rectangulo is { } r)
        {
            var escala = monitores.MaxBy(m => Solape(r, m.Dip)).Escala;
            ventana.MoveAndResize(new RectInt32(
                (int)Math.Round(r.X * escala), (int)Math.Round(r.Y * escala),
                (int)Math.Round(r.Ancho * escala), (int)Math.Round(r.Alto * escala)));
            return;
        }

        if (ventana.Presenter is OverlappedPresenter presentador)
        {
            presentador.Maximize();
        }
    }

    /// <summary>El estado actual de la ventana, o <c>null</c> si está minimizada (no cambia lo guardado).</summary>
    public static EstadoDeVentana? Leer(AppWindow ventana, nint hwnd)
    {
        if (ventana.Presenter is not OverlappedPresenter presentador || presentador.State == OverlappedPresenterState.Minimized)
        {
            return null;
        }

        if (presentador.State == OverlappedPresenterState.Maximized)
        {
            return new EstadoDeVentana(Maximizada: true, null);
        }

        var escala = GetDpiForWindow(hwnd) / DpiBase;
        return new EstadoDeVentana(false, new Rectangulo(
            ventana.Position.X / escala, ventana.Position.Y / escala, ventana.Size.Width / escala, ventana.Size.Height / escala));
    }

    /// <summary>Guarda el estado de la ventana en los ajustes del usuario. Un fallo al escribir no impide cerrar la app.</summary>
    public static void Guardar(ISettingsStore almacen, string carpetaPorDefecto, EstadoDeVentana? estado)
    {
        if (estado is null)
        {
            return;
        }

        try
        {
            almacen.Guardar(almacen.Cargar(carpetaPorDefecto) with { Ventana = estado });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Se pierde solo el recuerdo de la ventana; abre maximizada la próxima vez.
        }
    }

    private static List<(Rectangulo Dip, double Escala)> Monitores()
    {
        var lista = new List<(Rectangulo, double)>();
        foreach (var area in DisplayArea.FindAll())
        {
            var escala = EscalaDelMonitor(Win32Interop.GetMonitorFromDisplayId(area.DisplayId));
            var w = area.WorkArea;
            lista.Add((new Rectangulo(w.X / escala, w.Y / escala, w.Width / escala, w.Height / escala), escala));
        }

        return lista;
    }

    private static double Solape(Rectangulo a, Rectangulo b) =>
        Math.Max(0, Math.Min(a.X + a.Ancho, b.X + b.Ancho) - Math.Max(a.X, b.X))
        * Math.Max(0, Math.Min(a.Y + a.Alto, b.Y + b.Alto) - Math.Max(a.Y, b.Y));

    private static double EscalaDelMonitor(nint monitor) =>
        GetDpiForMonitor(monitor, 0, out var dpiX, out _) == 0 ? dpiX / DpiBase : 1.0;

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("shcore.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetDpiForMonitor(nint monitor, int tipo, out uint dpiX, out uint dpiY);
}
