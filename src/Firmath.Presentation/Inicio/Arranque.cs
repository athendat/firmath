// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Inicio;

/// <summary>
/// Qué pantalla se ve al abrir la app: la Mesa si ya hay certificado (recordado o elegido); Importar si falta el certificado; y la
/// Bienvenida, antes de todo, solo si tampoco hay ninguna apariencia guardada (la primera vez). Después atiende los PDF
/// que lleguen del shell («Firmar con FIRMATH»): el de la activación, si lo hay, y los que lleguen con la app abierta.
/// </summary>
public sealed class Arranque(
    INavigationService navegacion,
    MesaViewModel mesa,
    CertificadoEnSesion sesion,
    CrearApariencia apariencia,
    IShellIntegration shell,
    AbrirParaFirmar abrirParaFirmar)
{
    /// <summary>Muestra la Mesa y, encima, la pantalla que toque.</summary>
    public async Task IniciarAsync()
    {
        await MostrarLaPrimeraPantallaAsync().ConfigureAwait(true);
        shell.AlRecibirPdf(abrirParaFirmar.AbrirAsync);
    }

    private async Task MostrarLaPrimeraPantallaAsync()
    {
        await navegacion.IniciarAsync().ConfigureAwait(true);

        // Con certificados recordados, el predeterminado queda elegido.
        mesa.Actualizar();

        if (sesion.HayCertificado)
        {
            return;
        }

        if (apariencia.Actual() is null)
        {
            await navegacion.NavigateTo<BienvenidaViewModel>().ConfigureAwait(true);
        }
        else
        {
            await navegacion.NavigateTo<ImportarCertificadoViewModel>().ConfigureAwait(true);
        }
    }
}
