// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Inicio;

/// <summary>
/// El PDF que espera mientras se hace la configuración inicial (Bienvenida → Importar → Crear mi firma); al terminarla
/// se sigue con él en lugar de volver a la Mesa.
/// </summary>
/// <param name="Ruta">El PDF que llegó desde fuera de la app.</param>
public sealed record PdfTrasLaPrimeraVez(string Ruta);

/// <summary>
/// Un PDF que llega desde fuera de la app para firmarlo («Firmar con FIRMATH» en el Explorador): se deja lo que se
/// estuviera haciendo y se sigue el camino de Abrir PDF de la Mesa, que termina en Colocar. Si aún no hay certificado
/// o apariencia, antes se hace lo que falte de la configuración inicial con el PDF esperando. Si aún no se aceptaron los
/// textos legales, primero se piden, también con el PDF esperando.
/// </summary>
public sealed class AbrirParaFirmar(
    INavigationService navegacion,
    MesaViewModel mesa,
    CertificadoEnSesion sesion,
    CrearApariencia apariencia,
    ControlDeAceptacion aceptacion)
{
    public async Task AbrirAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        if (!aceptacion.EstaAceptada)
        {
            // La aceptación no deja volver a la Mesa: se abre de nuevo (o por primera vez) con este PDF esperando.
            await navegacion.NavigateTo<AceptacionViewModel>(new PdfTrasLaPrimeraVez(ruta)).ConfigureAwait(true);
            return;
        }

        await navegacion.VolverALaMesaAsync().ConfigureAwait(true);

        // Con certificados recordados, el predeterminado queda elegido.
        mesa.Actualizar();
        var hayApariencia = apariencia.Actual() is not null;
        if (sesion.HayCertificado && !hayApariencia)
        {
            // Lo que falta de la configuración inicial: crear la firma (2 de 2).
            await navegacion.NavigateTo<CrearFirmaViewModel>(new PdfTrasLaPrimeraVez(ruta)).ConfigureAwait(true);
        }
        else if (!hayApariencia)
        {
            await navegacion.NavigateTo<BienvenidaViewModel>(new PdfTrasLaPrimeraVez(ruta)).ConfigureAwait(true);
        }
        else
        {
            // Sin certificado, Abrir PDF pasa por Importar y sigue con el PDF.
            await mesa.AbrirPdfAsync(ruta).ConfigureAwait(true);
        }
    }
}
