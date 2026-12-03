// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Servicios;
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
        // El tema guardado en Ajustes, antes de dibujar nada (sin él, Claro, el predeterminado).
        _servicios.GetRequiredService<IThemeService>().Aplicar(TemaGuardado());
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

    private Tema TemaGuardado()
    {
        try
        {
            return _servicios.GetRequiredService<ISettingsStore>()
                .Cargar(_servicios.GetRequiredService<IRutasDeUsuario>().CarpetaDeFirmados).Tema;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Ajustes ilegibles: la app abre igual, con el tema predeterminado (Claro, AjustesDeUsuario.Predeterminados).
            return Tema.Claro;
        }
    }
}
