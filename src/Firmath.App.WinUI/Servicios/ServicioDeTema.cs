using Firmath.Presentation.Temas;

using Microsoft.UI.Xaml;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// <see cref="IThemeService"/> de Windows. El tema se aplica al elemento raíz de la ventana
/// (Application.RequestedTheme solo se puede fijar al arrancar); la ventana tiñe el Mica y los
/// botones de la barra de título cuando cambia el tema efectivo.
/// </summary>
public sealed class ServicioDeTema(MainWindow ventana) : IThemeService
{
    /// <inheritdoc />
    public Tema Actual { get; private set; } = Tema.ComoWindows;

    /// <inheritdoc />
    public void Aplicar(Tema tema)
    {
        Actual = tema;
        ventana.AplicarTema(tema switch
        {
            Tema.Claro => ElementTheme.Light,
            Tema.Oscuro => ElementTheme.Dark,
            _ => ElementTheme.Default,
        });
    }
}
