using Microsoft.UI.Xaml;

namespace Firmath.App.WinUI.Vistas;

/// <summary>Ayudas de x:Bind para las vistas: los ViewModels solo exponen bool.</summary>
public static class Vista
{
    /// <summary>Visible solo si <paramref name="valor"/> es falso.</summary>
    public static Visibility Oculto(bool valor) => valor ? Visibility.Collapsed : Visibility.Visible;
}
