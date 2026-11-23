// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Verificacion;
using Firmath.Presentation.Confirmar;

using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Ayudas de x:Bind para las vistas: los ViewModels solo exponen bool, enums, string, números y byte[].</summary>
public static class Vista
{
    /// <summary>Visible solo si <paramref name="valor"/> es falso.</summary>
    public static Visibility Oculto(bool valor) => valor ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>Visible solo si <paramref name="valor"/> es verdadero.</summary>
    public static Visibility Visible(bool valor) => valor ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>La línea que separa una fila de la siguiente; la última fila no la lleva.</summary>
    public static Thickness GrosorDeSeparador(bool separador) => separador ? new Thickness(0, 0, 0, 1) : new Thickness(0);

    /// <summary>Aviso (ámbar) se muestra como Warning; el resto de errores, como Error (lacre).</summary>
    public static InfoBarSeverity SeveridadDe(GravedadDeError gravedad) =>
        gravedad == GravedadDeError.Aviso ? InfoBarSeverity.Warning : InfoBarSeverity.Error;

    /// <summary>La negación, para activar un control mientras algo no ocurra.</summary>
    public static bool No(bool valor) => !valor;

    /// <summary>Visible solo si <paramref name="si"/> es verdadero y <paramref name="no"/> es falso.</summary>
    public static Visibility VisibleSiNo(bool si, bool no) => Visible(si && !no);

    /// <summary>Una imagen a partir de un PNG, o ninguna si no hay bytes.</summary>
    public static ImageSource? ImagenDe(byte[]? png)
    {
        if (png is not { Length: > 0 })
        {
            return null;
        }

        // Sin cerrar el flujo: la imagen puede terminar de leerlo después, y un MemoryStream no retiene nada nativo.
        var imagen = new BitmapImage();
        imagen.SetSource(new MemoryStream(png, writable: false).AsRandomAccessStream());
        return imagen;
    }

    /// <summary>Visible solo si hay un PNG que mostrar.</summary>
    public static Visibility SiHayImagen(byte[]? png) => Visible(png is { Length: > 0 });

    /// <summary>Margen que lleva un elemento alineado arriba a la izquierda hasta (x, y).</summary>
    public static Thickness Posicion(double x, double y) => new(x, y, 0, 0);

    /// <summary>El alto que corresponde a <paramref name="ancho"/> con la proporción de una página.</summary>
    public static double AltoProporcional(double ancho, double anchoDePagina, double altoDePagina) =>
        anchoDePagina > 0 ? ancho * altoDePagina / anchoDePagina : ancho;

    /// <summary>Seminegrita si <paramref name="destacado"/>.</summary>
    public static global::Windows.UI.Text.FontWeight Peso(bool destacado) => destacado ? FontWeights.SemiBold : FontWeights.Normal;

    /// <summary>El estado de una firma es Válida (sello-valido).</summary>
    public static Visibility EsValida(EstadoDeFirma estado) => Visible(estado == EstadoDeFirma.Valida);

    /// <summary>El estado de una firma es No comprobada (ámbar).</summary>
    public static Visibility EsNoComprobada(EstadoDeFirma estado) => Visible(estado == EstadoDeFirma.NoComprobada);

    /// <summary>El estado de una firma es Documento modificado o No válida (lacre).</summary>
    public static Visibility EsRechazada(EstadoDeFirma estado) =>
        Visible(estado is EstadoDeFirma.DocumentoModificado or EstadoDeFirma.NoValida);
}
