// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Vistas;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.App.Maui;

public partial class AppShell : Shell
{
    private readonly IServiceProvider _servicios;

    public AppShell(MesaPage mesa, IServiceProvider servicios)
    {
        _servicios = servicios;
        InitializeComponent();
        Items.Add(new ShellContent { Title = "FIRMATH", Route = "mesa", Content = mesa });
    }

    // El botón y el gesto Atrás del sistema pasan por la pila de Presentation para que no se
    // desincronice. Primero da a la pantalla la opción de cerrar algo abierto (una confirmación);
    // en la Mesa, Atrás sale de la app como siempre.
    protected override bool OnBackButtonPressed()
    {
        var navegacion = _servicios.GetRequiredService<INavigationService>();
        if (navegacion.ConsumirAtras())
        {
            return true;
        }

        if (!navegacion.PuedeVolver)
        {
            return base.OnBackButtonPressed();
        }

        _ = navegacion.VolverAsync();
        return true;
    }
}
