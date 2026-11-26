// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Colocar;

/// <summary>
/// El zoom y el desplazamiento de la hoja en Colocar del teléfono. Convierte entre la pantalla (dp, con el origen
/// arriba a la izquierda de la vista) y los puntos de la página tal como se ve, que son los que usa
/// <see cref="ColocarViewModel"/>. Sin tipos de interfaz: la vista solo le pasa los gestos (pellizcar, arrastrar).
/// </summary>
public sealed class VisorDeColocar
{
    /// <summary>Lo más que se puede ampliar la página, sobre el ajuste que cabe entera en la vista.</summary>
    public const double ZoomMaximo = 4;

    private double _escalaBase = 1;
    private double _anchoDePagina;
    private double _altoDePagina;
    private double _anchoDeVista;
    private double _altoDeVista;

    /// <summary>Cuántas veces está ampliada la página respecto al ajuste (de 1 a <see cref="ZoomMaximo"/>).</summary>
    public double Zoom { get; private set; } = 1;

    /// <summary>dp de pantalla por punto de la página, con el zoom aplicado.</summary>
    public double Escala => _escalaBase * Zoom;

    /// <summary>Dónde cae la esquina de arriba a la izquierda de la página, en la vista.</summary>
    public double OrigenX { get; private set; }

    public double OrigenY { get; private set; }

    /// <summary>Pone la página entera, centrada y sin zoom, en una vista de ese tamaño.</summary>
    public void Ajustar(double anchoDePagina, double altoDePagina, double anchoDeVista, double altoDeVista)
    {
        (_anchoDePagina, _altoDePagina, _anchoDeVista, _altoDeVista) = (anchoDePagina, altoDePagina, anchoDeVista, altoDeVista);
        _escalaBase = anchoDePagina > 0 && altoDePagina > 0
            ? Math.Min(anchoDeVista / anchoDePagina, altoDeVista / altoDePagina)
            : 1;
        Zoom = 1;
        Centrar();
    }

    /// <summary>De un punto de la vista al punto correspondiente de la página.</summary>
    public (double X, double Y) APagina(double x, double y) => ((x - OrigenX) / Escala, (y - OrigenY) / Escala);

    /// <summary>De un punto de la página al punto correspondiente de la vista.</summary>
    public (double X, double Y) APantalla(double x, double y) => (OrigenX + (x * Escala), OrigenY + (y * Escala));

    /// <summary>Multiplica el zoom por <paramref name="factor"/> dejando quieto el punto de la página que hay bajo el foco.</summary>
    public void Pellizcar(double factor, double focoX, double focoY)
    {
        var (px, py) = APagina(focoX, focoY);
        Zoom = Math.Clamp(Zoom * factor, 1, ZoomMaximo);
        OrigenX = focoX - (px * Escala);
        OrigenY = focoY - (py * Escala);
        Limitar();
    }

    /// <summary>Mueve la página; no deja vacío dentro de la vista.</summary>
    public void Desplazar(double dx, double dy)
    {
        OrigenX += dx;
        OrigenY += dy;
        Limitar();
    }

    private void Centrar()
    {
        OrigenX = (_anchoDeVista - (_anchoDePagina * Escala)) / 2;
        OrigenY = (_altoDeVista - (_altoDePagina * Escala)) / 2;
    }

    // Si la página es más pequeña que la vista en un eje, se centra; si es mayor, sus bordes no entran en la vista.
    private void Limitar()
    {
        OrigenX = Limitar(OrigenX, _anchoDePagina * Escala, _anchoDeVista);
        OrigenY = Limitar(OrigenY, _altoDePagina * Escala, _altoDeVista);
    }

    private static double Limitar(double origen, double tamano, double vista) =>
        tamano <= vista ? (vista - tamano) / 2 : Math.Clamp(origen, vista - tamano, 0);
}
