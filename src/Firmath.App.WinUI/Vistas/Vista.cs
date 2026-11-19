using Firmath.Presentation.Confirmar;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Ayudas de x:Bind para las vistas: los ViewModels solo exponen bool.</summary>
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
}
