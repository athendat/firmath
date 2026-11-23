// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Inicio;

/// <summary>
/// La pantalla que toca sobre la Mesa una vez aceptados los textos legales: ninguna si ya hay certificado (recordado o
/// elegido); Importar si falta el certificado; y la Bienvenida si tampoco hay ninguna apariencia guardada (la primera vez).
/// </summary>
public sealed class PrimeraPantalla(
    INavigationService navegacion,
    MesaViewModel mesa,
    CertificadoEnSesion sesion,
    CrearApariencia apariencia)
{
    /// <summary>Con la Mesa ya en la pila, abre encima lo que haga falta.</summary>
    public async Task MostrarAsync()
    {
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
