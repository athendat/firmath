// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Importar;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Inicio;

/// <summary>
/// La única entrada para un archivo recibido desde fuera de la app (Compartir y Abrir con en Android, el menú del
/// Explorador y Abrir con en Windows). Clasifica el archivo por su contenido: un certificado abre Importar con el
/// archivo ya cargado; cualquier otra cosa sigue el camino de Abrir PDF, con las comprobaciones del arranque.
/// </summary>
public sealed class RecibirArchivo(
    INavigationService navegacion,
    ControlDeAceptacion aceptacion,
    MesaViewModel mesa,
    AbrirParaFirmar abrirParaFirmar)
{
    /// <summary>Atiende un archivo recibido, ya copiado a una ruta local.</summary>
    /// <param name="ruta">La ruta local del archivo.</param>
    public async Task RecibirAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        if (ArchivoRecibido.EsCertificado(ruta))
        {
            if (!aceptacion.EstaAceptada)
            {
                // Antes de Importar se aceptan los textos legales; el certificado espera y se retoma al aceptar.
                await navegacion.NavigateTo<AceptacionViewModel>(new CertificadoRecibido(ruta)).ConfigureAwait(true);
                return;
            }

            // Volver a la Mesa evita apilar Importar encima de otra pantalla de arranque; con certificados recordados, el
            // predeterminado queda elegido, como al abrir un PDF.
            await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
            mesa.Actualizar();
            await navegacion.NavigateTo<ImportarCertificadoViewModel>(new CertificadoRecibido(ruta)).ConfigureAwait(true);
            return;
        }

        await abrirParaFirmar.AbrirAsync(ruta).ConfigureAwait(true);
    }

    /// <summary>Atiende un archivo recibido que no se pudo leer: la Mesa lo explica con su error y su salida.</summary>
    public async Task NoSePudoLeerAsync()
    {
        // Con «Antes de empezar» abierta no hay nada que explicar todavía: al aceptar, la Mesa aparece sin contexto y un
        // error guardado llegaría a verse después, sin saber de dónde viene. Por eso no se muestra ni se guarda.
        if (!aceptacion.EstaAceptada)
        {
            return;
        }

        await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
        mesa.MostrarArchivoRecibidoIlegible();
    }
}
