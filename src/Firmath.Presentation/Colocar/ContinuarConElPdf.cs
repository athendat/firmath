// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Colocar;

/// <summary>
/// El paso que sigue a tener el PDF y el certificado (desde la Mesa, Importar o Mis certificados): Colocar si la
/// plataforma sabe mostrar páginas, o Confirmar si todavía no (Android, hasta su ticket de Colocar) o si se venía de
/// Confirmar a cambiar de certificado (se vuelve allí con la colocación que ya se eligió).
/// </summary>
public sealed class ContinuarConElPdf(INavigationService navegacion, IPdfPageRenderer paginas)
{
    public Task EjecutarAsync(PdfParaFirmar pdf) =>
        paginas is SinPaginas || navegacion.Pila.Contains(typeof(ConfirmarViewModel))
            ? navegacion.NavigateTo<ConfirmarViewModel>(pdf)
            : navegacion.NavigateTo<ColocarViewModel>(pdf);
}
