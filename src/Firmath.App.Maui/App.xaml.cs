// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Servicios;
using Firmath.Presentation.Ajustes;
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

        // Las barras del sistema siguen al tema (Ajustes o el modo del teléfono) con la app abierta.
        BarrasDelSistema.SeguirElTema(this);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // El tema que el usuario guardó en Ajustes (Sistema si nunca lo cambió), antes de mostrar la primera pantalla.
        // Si los ajustes no se pueden leer (disco o permisos), se arranca con Sistema: un fallo de lectura no tumba el arranque.
        Tema tema;
        try
        {
            var carpetaPorDefecto = _servicios.GetRequiredService<IRutasDeUsuario>().CarpetaDeFirmados;
            tema = _servicios.GetRequiredService<ISettingsStore>().Cargar(carpetaPorDefecto).Tema;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            tema = Tema.Sistema;
        }

        _servicios.GetRequiredService<IServicioDeTema>().Aplicar(tema);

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
