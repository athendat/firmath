using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Mesa;

/// <summary>La Mesa: pantalla principal y raíz de la navegación.</summary>
public sealed partial class MesaViewModel(IFilePicker selector, IPdfEngine motor, CertificadoEnSesion sesion, INavigationService navegacion)
    : ObservableObject
{
    private string _rutaPendiente = string.Empty;
    private SalidaDeError _salida;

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

    public string ContrasenaPdfEtiqueta { get; } = Textos.Confirmar_ContrasenaPdfEtiqueta;

    public string AbrirPdfTexto { get; } = Textos.Abrir_AbrirPdf;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string? _errorFrase;

    [ObservableProperty]
    private string _errorPalabra = string.Empty;

    [ObservableProperty]
    private GravedadDeError _errorGravedad = GravedadDeError.Error;

    [ObservableProperty]
    private string _errorSalida = string.Empty;

    /// <summary>Si hay que escribir la contraseña de apertura del PDF que no se pudo abrir.</summary>
    [ObservableProperty]
    private bool _pideContrasenaPdf;

    [ObservableProperty]
    private string _contrasenaPdf = string.Empty;

    public bool HayError => !string.IsNullOrEmpty(ErrorFrase);

    [RelayCommand]
    private async Task ElegirPdfAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await AbrirPdfAsync(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Abre el PDF elegido o soltado en la Mesa. Si no se puede abrir, el error se muestra aquí, con su salida.
    /// Si se abre, sin certificado en esta sesión pasa antes por Importar y sigue con el PDF al terminar.
    /// </summary>
    /// <param name="ruta">El PDF.</param>
    /// <param name="contrasenaPdf">La contraseña de apertura, si el usuario la escribió.</param>
    public async Task AbrirPdfAsync(string ruta, string? contrasenaPdf = null)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        Arrastrando = false;
        LimpiarError();
        var contrasena = string.IsNullOrEmpty(contrasenaPdf) ? null : contrasenaPdf;

        // Abrir el PDF lee el archivo y puede reparar su estructura: fuera del hilo de la interfaz.
        var fallo = await Task.Run(() => ComprobarApertura(ruta, contrasena)).ConfigureAwait(true);
        if (fallo is { } descripcion)
        {
            _rutaPendiente = ruta;
            MostrarError(descripcion);
            ContrasenaPdf = string.Empty;

            // El error se ve en la Mesa: si el PDF se abrió desde Verificar, se vuelve a la Mesa.
            await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
            return;
        }

        PideContrasenaPdf = false;
        ContrasenaPdf = string.Empty;
        var pdf = new PdfParaFirmar(ruta, contrasena);
        await (sesion.HayCertificado
            ? navegacion.NavigateTo<ConfirmarViewModel>(pdf)
            : navegacion.NavigateTo<ImportarCertificadoViewModel>(pdf)).ConfigureAwait(true);
    }

    /// <summary>"Abrir PDF" con la contraseña escrita en la Mesa.</summary>
    [RelayCommand]
    private Task AbrirConContrasenaAsync() => AbrirPdfAsync(_rutaPendiente, ContrasenaPdf);

    /// <summary>La salida del error mostrado: escribir la contraseña o elegir otro PDF.</summary>
    [RelayCommand]
    private async Task SalidaAsync()
    {
        var salida = _salida;
        LimpiarError();
        if (salida == SalidaDeError.EscribirContrasenaPdf)
        {
            PideContrasenaPdf = true;
        }
        else
        {
            await ElegirPdfAsync().ConfigureAwait(true);
        }
    }

    /// <summary>Qué falla al abrir el PDF, o null si se abre bien. Un PDF que el motor tuvo que reparar cuenta como dañado.</summary>
    private ConfirmarViewModel.DescripcionDeError? ComprobarApertura(string ruta, string? contrasena)
    {
        try
        {
            var documento = motor.Abrir(ruta, contrasena);
            return documento.Reparado ? ConfirmarViewModel.Describir(ErrorDeFirma.PdfDanado) : null;
        }
        catch (PdfEngineException ex)
        {
            return DescribirApertura(ex.Fallo);
        }
    }

    /// <summary>Palabra, gravedad, frase y salida de cada error al abrir el PDF.</summary>
    internal static ConfirmarViewModel.DescripcionDeError DescribirApertura(FalloPdf fallo) => fallo switch
    {
        FalloPdf.Protegido => ConfirmarViewModel.Describir(ErrorDeFirma.PdfProtegido),
        FalloPdf.ContrasenaIncorrecta => ConfirmarViewModel.Describir(ErrorDeFirma.ContrasenaPdfIncorrecta),
        FalloPdf.Ilegible => new(Textos.Error_PalabraArchivoNoValido, GravedadDeError.Error, Textos.Abrir_ErrorNoEsPdf, SalidaDeError.ElegirPdf),
        _ => ConfirmarViewModel.Describir(ErrorDeFirma.PdfDanado),
    };

    private void MostrarError(ConfirmarViewModel.DescripcionDeError descripcion)
    {
        _salida = descripcion.Salida;
        ErrorPalabra = descripcion.Palabra;
        ErrorGravedad = descripcion.Gravedad;
        ErrorFrase = descripcion.Frase;
        ErrorSalida = ConfirmarViewModel.TextoDeSalida(descripcion.Salida);
    }

    private void LimpiarError()
    {
        _salida = SalidaDeError.Ninguna;
        ErrorFrase = null;
        ErrorSalida = string.Empty;
    }
}
