// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;

namespace Firmath.Core.Firma;

/// <summary>
/// Área en puntos PDF (1/72 pulgada) con origen arriba a la izquierda de la página tal como se ve
/// (con el CropBox y /Rotate aplicados). Es lo que maneja la interfaz al colocar.
/// </summary>
public readonly record struct AreaEnPagina(double X, double Y, double Ancho, double Alto)
{
    public double Derecha => X + Ancho;
    public double Abajo => Y + Alto;
    public bool Vacia => Ancho <= 0 || Alto <= 0;

    /// <summary>Intersección con área positiva (tocarse en un borde no cuenta).</summary>
    public bool SeSuperpone(AreaEnPagina o) => !Vacia && !o.Vacia && X < o.Derecha && o.X < Derecha && Y < o.Abajo && o.Y < Abajo;
}

/// <summary>
/// Conversión, portada de la demo, entre la vista (origen arriba, página con su rotación) y el espacio de usuario del
/// PDF (origen abajo a la izquierda, sin rotar). Tiene en cuenta el CropBox y /Rotate 0/90/180/270.
/// </summary>
public readonly record struct GeometriaPagina(double CajaX, double CajaY, double CajaAncho, double CajaAlto, int Rotacion)
{
    public static GeometriaPagina De(PaginaPdf pagina)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        var cb = pagina.CropBox;
        return new(cb.Izquierda, cb.Abajo, cb.Ancho, cb.Alto, pagina.Rotacion);
    }

    /// <summary>Rotación normalizada a 0, 90, 180 o 270 (sentido horario, como /Rotate).</summary>
    public int Giro => ((Rotacion % 360) + 360) % 360 / 90 * 90;

    /// <summary>Ancho y alto de la página tal como se ve.</summary>
    public (double Ancho, double Alto) Tamano => Giro is 90 or 270 ? (CajaAlto, CajaAncho) : (CajaAncho, CajaAlto);

    // (u, v): coordenadas en la página sin rotar, origen arriba a la izquierda del CropBox.
    private (double U, double V) VistaASinRotar(double x, double y) => Giro switch
    {
        90 => (y, CajaAlto - x),
        180 => (CajaAncho - x, CajaAlto - y),
        270 => (CajaAncho - y, x),
        _ => (x, y),
    };

    private (double X, double Y) SinRotarAVista(double u, double v) => Giro switch
    {
        90 => (CajaAlto - v, u),
        180 => (CajaAncho - u, CajaAlto - v),
        270 => (v, CajaAncho - u),
        _ => (u, v),
    };

    /// <summary>De la vista al espacio de usuario del PDF.</summary>
    public CajaPdf AUsuario(AreaEnPagina r)
    {
        var (u1, v1) = VistaASinRotar(r.X, r.Y);
        var (u2, v2) = VistaASinRotar(r.Derecha, r.Abajo);
        double uMin = Math.Min(u1, u2), uMax = Math.Max(u1, u2), vMax = Math.Max(v1, v2), vMin = Math.Min(v1, v2);
        return CajaPdf.DesdeTamano(CajaX + uMin, CajaY + CajaAlto - vMax, uMax - uMin, vMax - vMin);
    }

    /// <summary>Del espacio de usuario del PDF a la vista.</summary>
    public AreaEnPagina AVista(CajaPdf caja)
    {
        double u1 = caja.Izquierda - CajaX, u2 = caja.Derecha - CajaX;
        double v1 = CajaY + CajaAlto - caja.Arriba, v2 = CajaY + CajaAlto - caja.Abajo;
        var (x1, y1) = SinRotarAVista(u1, v1);
        var (x2, y2) = SinRotarAVista(u2, v2);
        return new AreaEnPagina(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));
    }
}
