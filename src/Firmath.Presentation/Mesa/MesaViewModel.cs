using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core.Certificados;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Mesa;

/// <summary>La Mesa: pantalla principal y raíz de la navegación.</summary>
public sealed partial class MesaViewModel(
    IFilePicker selector,
    CertificadoEnSesion sesion,
    INavigationService navegacion,
    GestionarCertificados certificados) : ObservableObject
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

    /// <summary>Si la cabecera muestra la etiqueta del certificado (hay uno elegido).</summary>
    [ObservableProperty]
    private bool _hayEtiquetaDeCertificado;

    /// <summary>«María Pérez Díaz · vigente hasta mar. 2028», o «· vence pronto» / «· vencido».</summary>
    [ObservableProperty]
    private string _etiquetaDeCertificado = string.Empty;

    /// <summary>El mismo dato para lectores de pantalla, terminado en «Ver mis certificados».</summary>
    [ObservableProperty]
    private string _etiquetaDeCertificadoAccesible = string.Empty;

    /// <summary>La etiqueta va en ámbar cuando el certificado vence pronto.</summary>
    [ObservableProperty]
    private bool _etiquetaDeCertificadoAmbar;

    /// <summary>Si la Mesa avisa de que un certificado vence pronto.</summary>
    [ObservableProperty]
    private bool _hayAviso;

    /// <summary>La frase en negrita del aviso: «Tu certificado vence el {fecha}.».</summary>
    [ObservableProperty]
    private string _avisoFrase = string.Empty;

    /// <summary>El resto del aviso: «Renuévalo antes para seguir firmando.».</summary>
    [ObservableProperty]
    private string _avisoResto = string.Empty;

    /// <summary>
    /// Pone al día la etiqueta y el aviso con los certificados de hoy. Si en esta sesión aún no hay certificado
    /// elegido, toma el predeterminado de los recordados (que no esté vencido).
    /// </summary>
    public void Actualizar()
    {
        var lista = certificados.Listar();
        if (!sesion.HayCertificado
            && lista.FirstOrDefault(c => c.Predeterminado && c.Estado != EstadoDeCertificado.Vencido) is { } predeterminado)
        {
            sesion.Elegir(predeterminado.Guardado.Pkcs12, predeterminado.Datos);
        }

        ActualizarEtiqueta();
        ActualizarAviso(lista);
    }

    private void ActualizarEtiqueta()
    {
        HayEtiquetaDeCertificado = sesion.Datos is not null;
        if (sesion.Datos is not { } datos)
        {
            return;
        }

        var estado = certificados.EstadoDe(datos);
        EtiquetaDeCertificadoAmbar = estado == EstadoDeCertificado.VencePronto;
        (EtiquetaDeCertificado, EtiquetaDeCertificadoAccesible) = estado switch
        {
            EstadoDeCertificado.Vigente => (
                Formato.Aplicar(Textos.Certificados_EtiquetaVigente, datos.Titular, FechasEnEspanol.MesCorto(datos.ValidoHasta)),
                Formato.Aplicar(Textos.Certificados_EtiquetaAccesibleVigente, datos.Titular, FechasEnEspanol.MesYAnio(datos.ValidoHasta))),
            EstadoDeCertificado.VencePronto => (
                Formato.Aplicar(Textos.Certificados_EtiquetaVencePronto, datos.Titular),
                Formato.Aplicar(Textos.Certificados_EtiquetaAccesibleVencePronto, datos.Titular)),
            _ => (
                Formato.Aplicar(Textos.Certificados_EtiquetaVencido, datos.Titular),
                Formato.Aplicar(Textos.Certificados_EtiquetaAccesibleVencido, datos.Titular)),
        };
    }

    private void ActualizarAviso(IReadOnlyList<CertificadoListado> recordados)
    {
        // El que vence pronto; si hay varios, el predeterminado y luego el que antes vence.
        var porVencer = recordados
            .Where(c => c.Estado == EstadoDeCertificado.VencePronto)
            .OrderByDescending(c => c.Predeterminado)
            .ThenBy(c => c.Datos.ValidoHasta)
            .FirstOrDefault();
        HayAviso = porVencer is not null;
        if (porVencer is null)
        {
            return;
        }

        var fecha = FechasEnEspanol.DiaYMes(porVencer.Datos.ValidoHasta);
        AvisoFrase = recordados.Count == 1
            ? Formato.Aplicar(Textos.Certificados_AvisoUno, fecha)
            : Formato.Aplicar(Textos.Certificados_AvisoVarios, porVencer.Datos.Titular, fecha);
        AvisoResto = Textos.Certificados_AvisoResto;
    }

    /// <summary>La etiqueta de la cabecera y el aviso llevan a Mis certificados.</summary>
    [RelayCommand]
    private Task AbrirMisCertificadosAsync() => navegacion.NavigateTo<CertificadosViewModel>();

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
        Actualizar();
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
