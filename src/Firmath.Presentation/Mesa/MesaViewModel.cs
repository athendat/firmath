using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Mesa;

/// <summary>Un firmado reciente tal como se muestra en la Mesa.</summary>
/// <param name="Ruta">Dónde está el firmado.</param>
/// <param name="Nombre">El nombre del archivo.</param>
/// <param name="Donde">"Página 3" o "Sin firma visible".</param>
/// <param name="Cuando">"Hoy, 10:42", "Ayer, 16:05" o "6 nov.".</param>
/// <param name="Aria">La descripción que leen los lectores de pantalla.</param>
/// <param name="Separador">Si la fila lleva línea debajo (todas menos la última).</param>
public sealed record RecienteDeMesa(string Ruta, string Nombre, string Donde, string Cuando, string Aria, bool Separador);

/// <summary>La Mesa: pantalla principal y raíz de la navegación.</summary>
public sealed partial class MesaViewModel(
    IFilePicker selector,
    CertificadoEnSesion sesion,
    INavigationService navegacion,
    IRecentDocumentsStore almacenDeRecientes,
    IClock reloj,
    GestionarCertificados certificados) : ObservableObject
{
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>Título de la tarjeta principal.</summary>
    public string Titulo { get; } = Textos.Mesa_Titulo;

    /// <summary>Los tres pasos, en una frase.</summary>
    public string Indicacion { get; } = Textos.Mesa_Indicacion;

    /// <summary>Texto de "Firmados hace poco" cuando aún no hay ninguno.</summary>
    public string SinRecientes { get; } = Textos.Mesa_SinRecientes;

    /// <summary>"Firmados hace poco".</summary>
    public string TituloRecientes { get; } = Textos.Recientes_Titulo;

    /// <summary>Los últimos firmados, el más reciente primero. Se recarga al volver a la Mesa.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayRecientes))]
    private IReadOnlyList<RecienteDeMesa> _recientes = [];

    /// <summary>Si hay algún firmado que listar; si no, se muestra <see cref="SinRecientes"/>.</summary>
    public bool HayRecientes => Recientes.Count > 0;

    /// <summary>Vuelve a leer los recientes del almacén. La Mesa lo hace cada vez que se muestra.</summary>
    public void RecargarRecientes()
    {
        var ahora = reloj.Ahora.ToLocalTime();
        var lista = almacenDeRecientes.Leer();
        Recientes = [.. lista.Select((r, i) => Presentar(r, ahora, i < lista.Count - 1))];
    }

    /// <summary>Abre el firmado reciente en Verificar. Si ya no existe, Verificar lo explica y lo quita de la lista.</summary>
    [RelayCommand]
    private Task AbrirRecienteAsync(RecienteDeMesa reciente) =>
        navegacion.NavigateTo<Verificar.VerificarViewModel>(reciente.Ruta);

    private static RecienteDeMesa Presentar(RecienteDeFirmado r, DateTimeOffset ahora, bool separador)
    {
        var donde = r.Pagina is { } pagina
            ? Formato.Aplicar(Textos.Recientes_Pagina, pagina)
            : Textos.Recientes_SinFirmaVisible;
        var cuando = Cuando(r.Fecha.ToLocalTime(), ahora);
        return new RecienteDeMesa(
            r.Ruta,
            r.Nombre,
            donde,
            cuando,
            Formato.Aplicar(Textos.Recientes_Aria, r.Nombre, donde, cuando),
            separador);
    }

    private static string Cuando(DateTimeOffset fecha, DateTimeOffset ahora)
    {
        var hoy = ahora.Date;
        var hora = fecha.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (fecha.Date == hoy)
        {
            return Formato.Aplicar(Textos.Recientes_Hoy, hora);
        }

        if (fecha.Date == hoy.AddDays(-1))
        {
            return Formato.Aplicar(Textos.Recientes_Ayer, hora);
        }

        return fecha.ToString("d MMM.", Espanol);
    }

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
}
