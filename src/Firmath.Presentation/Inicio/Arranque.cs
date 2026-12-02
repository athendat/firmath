// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Legal;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Inicio;

/// <summary>
/// Qué pantalla se ve al abrir la app. Antes de todo, la aceptación de los textos legales si aún no se aceptaron los de
/// esta versión; después, la que indique <see cref="PrimeraPantalla"/> (la Mesa, Importar o la Bienvenida). Luego atiende
/// los archivos que lleguen del shell («Firmar con FIRMATH»): el de la activación, si lo hay, y los que lleguen con la app abierta.
/// Cada uno pasa por <see cref="RecibirArchivo"/>, la entrada única de los archivos recibidos.
/// </summary>
public sealed class Arranque(
    INavigationService navegacion,
    ControlDeAceptacion aceptacion,
    PrimeraPantalla primeraPantalla,
    IShellIntegration shell,
    RecibirArchivo recibirArchivo)
{
    /// <summary>Muestra la Mesa y, encima, la pantalla que toque.</summary>
    public async Task IniciarAsync()
    {
        await navegacion.IniciarAsync().ConfigureAwait(true);

        if (aceptacion.EstaAceptada)
        {
            await primeraPantalla.MostrarAsync().ConfigureAwait(true);
        }
        else
        {
            await navegacion.NavigateTo<AceptacionViewModel>().ConfigureAwait(true);
        }

        shell.AlRecibirArchivo(recibirArchivo.RecibirAsync);
    }
}
