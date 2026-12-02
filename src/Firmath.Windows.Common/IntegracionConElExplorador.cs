// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text;

using Firmath.Presentation.Servicios;

namespace Firmath.Windows.Common;

/// <summary>
/// «Firmar con FIRMATH» en el menú del Explorador. El comando del menú moderno (IExplorerCommand) y el verbo clásico
/// lanzan la app con <c>--firmar "ruta"</c>; «Abrir con» la activa con el archivo. La app le pasa cada activación (la
/// suya y las que otras instancias le redirigen) y esta clase entrega los archivos en el hilo de la interfaz; los que llegan
/// antes de que la app esté lista esperan.
/// </summary>
public sealed class IntegracionConElExplorador(IDispatcher hiloDeInterfaz) : IShellIntegration
{
    /// <summary>La opción de la línea de comandos que precede a la ruta del archivo.</summary>
    public const string OpcionFirmar = "--firmar";

    private readonly object _cerrojo = new();
    private readonly List<string> _pendientes = [];
    private Func<string, Task>? _recibir;

    /// <inheritdoc />
    public void AlRecibirArchivo(Func<string, Task> recibir)
    {
        ArgumentNullException.ThrowIfNull(recibir);
        string[] pendientes;
        lock (_cerrojo)
        {
            _recibir = recibir;
            pendientes = [.. _pendientes];
            _pendientes.Clear();
        }

        foreach (var ruta in pendientes)
        {
            Entregar(recibir, ruta);
        }
    }

    /// <summary>Una activación de tipo Launch: abre el archivo si los argumentos traen <c>--firmar "ruta"</c>.</summary>
    public void RecibirArgumentos(string? argumentos)
    {
        if (RutaEn(argumentos) is { } ruta)
        {
            RecibirArchivo(ruta);
        }
    }

    /// <summary>Una activación de tipo File («Abrir con»), o la ruta ya extraída de los argumentos.</summary>
    public void RecibirArchivo(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        Func<string, Task>? recibir;
        lock (_cerrojo)
        {
            recibir = _recibir;
            if (recibir is null)
            {
                _pendientes.Add(ruta);
                return;
            }
        }

        Entregar(recibir, ruta);
    }

    // Como un comando de la interfaz: si recibir falla, la excepción llega al hilo de la interfaz en lugar de perderse.
    private void Entregar(Func<string, Task> recibir, string ruta) =>
        _ = hiloDeInterfaz.InvokeAsync(async () => await recibir(ruta).ConfigureAwait(true));

    /// <summary>La ruta que sigue a <see cref="OpcionFirmar"/>, con o sin comillas, o null si no la hay.</summary>
    internal static string? RutaEn(string? argumentos)
    {
        var partes = Partir(argumentos ?? string.Empty);
        var i = partes.FindIndex(p => string.Equals(p, OpcionFirmar, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < partes.Count && !string.IsNullOrWhiteSpace(partes[i + 1]) ? partes[i + 1] : null;
    }

    // Separa por espacios respetando las comillas dobles. Las rutas de Windows no llevan comillas dentro.
    private static List<string> Partir(string argumentos)
    {
        var partes = new List<string>();
        var actual = new StringBuilder();
        var entreComillas = false;
        var hayParte = false;
        foreach (var c in argumentos)
        {
            if (c == '"')
            {
                entreComillas = !entreComillas;
                hayParte = true;
            }
            else if (char.IsWhiteSpace(c) && !entreComillas)
            {
                if (hayParte)
                {
                    partes.Add(actual.ToString());
                    actual.Clear();
                    hayParte = false;
                }
            }
            else
            {
                actual.Append(c);
                hayParte = true;
            }
        }

        if (hayParte)
        {
            partes.Add(actual.ToString());
        }

        return partes;
    }
}
