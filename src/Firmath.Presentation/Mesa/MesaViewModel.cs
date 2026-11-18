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

    /// <summary>"¿Recibiste un PDF firmado? Verifícalo".</summary>
    public string VerificarEnlace { get; } = Textos.Verificar_Enlace;

    /// <summary>Elige un PDF recibido y abre Verificar con él.</summary>
    [RelayCommand]
    private async Task VerificarAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await navegacion.NavigateTo<Verificar.VerificarViewModel>(ruta).ConfigureAwait(true);
        }
    }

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
}
