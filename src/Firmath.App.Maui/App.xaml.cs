// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Inicio;
using Firmath.Presentation.Servicios;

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
        // La app es clara con Papel (ADR 0007): el modo noche del teléfono no cambia FIRMATH.
        // Solo la compilación de depuración con FirmathTemaOscuro la fuerza a oscuro.
#if FORZAR_TEMA_OSCURO
        // Solo con -p:FirmathTemaOscuro=true: Ajustes en Papel nocturno, para probarlo en el teléfono.
        UserAppTheme = AppTheme.Dark;
#else
        UserAppTheme = AppTheme.Light;
#endif
        var ventana = new Window(_servicios.GetRequiredService<AppShell>());
        ventana.Created += async (_, _) =>
        {
            // La Mesa y, encima, lo que toque: «Antes de empezar» si faltan por aceptar los textos legales; si no, la
            // Bienvenida la primera vez, o pedir el certificado si falta.
            await _servicios.GetRequiredService<Arranque>().IniciarAsync();

            // Lo que llegó con Compartir → FIRMATH mientras la app arrancaba.
            _servicios.GetRequiredService<Servicios.ArchivosRecibidos>().MesaLista();
        };
        return ventana;
    }
}
