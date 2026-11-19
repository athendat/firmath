using Firmath.Core.Firma;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Inicio;

/// <summary>
/// Qué pantalla se ve al abrir la app: la Mesa si ya hay certificado (recordado o elegido); Importar si falta el certificado; y la
/// Bienvenida, antes de todo, solo si tampoco hay ninguna apariencia guardada (la primera vez).
/// </summary>
public sealed class Arranque(
    INavigationService navegacion, MesaViewModel mesa, CertificadoEnSesion sesion, CrearApariencia apariencia)
{
    /// <summary>Muestra la Mesa y, encima, la pantalla que toque.</summary>
    public async Task IniciarAsync()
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
