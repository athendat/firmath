using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Certificados;

/// <summary>
/// La tarjeta del certificado predeterminado al pie de la barra lateral (ADR 0004, Windows). Muestra su titular y hasta cuándo
/// es vigente, avisa si vence pronto y lleva a Mis certificados. Sin certificado predeterminado, invita a importar uno.
/// Se actualiza sola: escucha los cambios de <see cref="GestionarCertificados"/>.
/// </summary>
public sealed partial class TarjetaDelCertificado : ObservableObject
{
    private readonly GestionarCertificados _gestion;
    // Una fábrica, no la navegación: la ventana (que muestra la tarjeta) depende de la navegación, así que resolverla al
    // construir la tarjeta formaría un ciclo. Se resuelve al pulsarla.
    private readonly Func<INavigationService> _navegacion;

    public TarjetaDelCertificado(GestionarCertificados gestion, Func<INavigationService> navegacion)
    {
        _gestion = gestion;
        _navegacion = navegacion;
        gestion.Cambiado += (_, _) => Actualizar();
        Actualizar();
    }

    /// <summary>Si hay un certificado predeterminado que sirva para firmar (no vencido).</summary>
    [ObservableProperty]
    private bool _hayCertificado;

    /// <summary>El titular, o «Sin certificado predeterminado».</summary>
    [ObservableProperty]
    private string _titular = string.Empty;

    /// <summary>«Vigente hasta mar. 2028», «Vence pronto · hasta mar. 2028» o la invitación a importar.</summary>
    [ObservableProperty]
    private string _linea = string.Empty;

    /// <summary>«Vigente» o «Vence pronto»; vacío sin certificado.</summary>
    [ObservableProperty]
    private string _palabra = string.Empty;

    /// <summary>Vence pronto: el icono y la línea van en ámbar.</summary>
    [ObservableProperty]
    private bool _vencePronto;

    /// <summary>El nombre que leen los lectores de pantalla.</summary>
    [ObservableProperty]
    private string _accesible = string.Empty;

    /// <summary>El icono que se ve: el de vigente, el de aviso, o el de importar (sin certificado). Solo uno a la vez.</summary>
    [ObservableProperty]
    private bool _mostrarVigente;

    [ObservableProperty]
    private bool _mostrarAviso;

    [ObservableProperty]
    private bool _mostrarImportar;

    /// <summary>Vuelve a leer el predeterminado. Lo llama sola cada vez que cambian los certificados recordados.</summary>
    public void Actualizar()
    {
        var predeterminado = _gestion.Listar()
            .FirstOrDefault(c => c.Predeterminado && c.Estado != EstadoDeCertificado.Vencido);
        HayCertificado = predeterminado is not null;
        if (predeterminado is not { } certificado)
        {
            Titular = Textos.Tarjeta_SinCertificado;
            Linea = Textos.Tarjeta_Invitacion;
            Palabra = string.Empty;
            VencePronto = false;
            Accesible = Textos.Tarjeta_AccesibleSinCertificado;
            MostrarVigente = false;
            MostrarAviso = false;
            MostrarImportar = true;
            return;
        }

        var estado = certificado.Estado;
        VencePronto = estado == EstadoDeCertificado.VencePronto;
        Titular = certificado.Datos.Titular;
        Palabra = VencePronto ? Textos.Certificados_PalabraVencePronto : Textos.Certificados_PalabraVigente;
        Linea = Formato.Aplicar(
            VencePronto ? Textos.Tarjeta_VencePronto : Textos.Tarjeta_Vigente,
            FechasEnEspanol.MesCorto(certificado.Datos.ValidoHasta));
        Accesible = EtiquetaDelCertificado.De(estado, certificado.Datos).Accesible;
        MostrarVigente = !VencePronto;
        MostrarAviso = VencePronto;
        MostrarImportar = false;
    }

    /// <summary>Pulsar la tarjeta: Mis certificados si hay uno; si no, Importar.</summary>
    [RelayCommand]
    private Task AbrirAsync() => HayCertificado
        ? _navegacion().IrADestinoAsync(DestinoPrincipal.MisCertificados)
        : _navegacion().NavigateTo<ImportarCertificadoViewModel>();
}
