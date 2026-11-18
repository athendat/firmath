using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Mesa;

/// <summary>La Mesa: pantalla principal y raíz de la navegación.</summary>
public sealed partial class MesaViewModel(IFilePicker selector, CertificadoEnSesion sesion, INavigationService navegacion)
    : ObservableObject
{
    /// <summary>Título de la tarjeta principal.</summary>
    public string Titulo { get; } = Textos.Mesa_Titulo;

    /// <summary>Los tres pasos, en una frase.</summary>
    public string Indicacion { get; } = Textos.Mesa_Indicacion;

    /// <summary>Texto de "Firmados hace poco" cuando aún no hay ninguno.</summary>
    public string SinRecientes { get; } = Textos.Mesa_SinRecientes;

    public string ZonaTitulo { get; } = Textos.Mesa_ZonaTitulo;

    public string ZonaAntes { get; } = Textos.Mesa_ZonaAntes;

    public string ZonaElegir { get; } = Textos.Mesa_ZonaElegir;

    public string ZonaSoltar { get; } = Textos.Mesa_Soltar;

    /// <summary>Mientras se arrastra un archivo sobre la zona (borde en tinta y fondo lavado).</summary>
    [ObservableProperty]
    private bool _arrastrando;

    [RelayCommand]
    private async Task ElegirPdfAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await AbrirPdfAsync(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Abre el PDF elegido o soltado en la Mesa. Sin certificado en esta sesión, pasa antes por Importar
    /// y sigue con el PDF al terminar.
    /// </summary>
    public Task AbrirPdfAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        Arrastrando = false;
        return sesion.HayCertificado
            ? navegacion.NavigateTo<ConfirmarViewModel>(ruta)
            : navegacion.NavigateTo<ImportarCertificadoViewModel>(ruta);
    }

    /// <summary>
    /// Un archivo que llegó con Compartir → FIRMATH (ya copiado a una ruta local). Un certificado abre
    /// Importar con ese archivo; cualquier otra cosa sigue el camino de Abrir PDF.
    /// </summary>
    public Task RecibirArchivoAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        return ArchivoRecibido.EsCertificado(ruta)
            ? navegacion.NavigateTo<ImportarCertificadoViewModel>(new CertificadoRecibido(ruta))
            : AbrirPdfAsync(ruta);
    }
}
