using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Temas;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.App.Maui;

public partial class App : Application
{
    private readonly IServiceProvider _servicios;

    public App(IServiceProvider servicios)
    {
        _servicios = servicios;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var ventana = new Window(_servicios.GetRequiredService<AppShell>());
        ventana.Created += async (_, _) =>
        {
            // Del sistema hasta que los Ajustes guarden el tema elegido.
            _servicios.GetRequiredService<IThemeService>().Aplicar(Tema.DelSistema);
            await _servicios.GetRequiredService<INavigationService>().IniciarAsync();

            // Lo que llegó con Compartir → FIRMATH mientras la app arrancaba.
            _servicios.GetRequiredService<Servicios.ArchivosRecibidos>().MesaLista();
        };
        return ventana;
    }
}
