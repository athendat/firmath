// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Certificados;

/// <summary>
/// La tarjeta del certificado predeterminado al pie de la barra lateral (ADR 0004, Windows). Muestra su titular y hasta cuándo
/// es vigente, avisa si vence pronto o si ya venció (e invita a importar o elegir otro) y lleva a Mis certificados. Sin
/// certificado predeterminado, invita a importar uno.
/// Se actualiza sola: escucha los cambios de <see cref="GestionarCertificados"/>.
/// </summary>
public sealed partial class TarjetaDelCertificado : ObservableObject
{
    private readonly GestionarCertificados _gestion;
    // Una fábrica, no la navegación: la ventana (que muestra la tarjeta) depende de la navegación, así que resolverla al
    // construir la tarjeta formaría un ciclo. Se resuelve al pulsarla.
    private readonly Func<INavigationService> _navegacion;
    private readonly IClock _reloj;

    public TarjetaDelCertificado(GestionarCertificados gestion, Func<INavigationService> navegacion, IClock reloj)
    {
        _gestion = gestion;
        _navegacion = navegacion;
        _reloj = reloj;
        gestion.Cambiado += (_, _) => Actualizar();
        Actualizar();
    }

    /// <summary>El estado de la tarjeta. De él salen el icono que se ve y adónde lleva pulsarla.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCertificado), nameof(VencePronto), nameof(Vencido),
        nameof(MostrarVigente), nameof(MostrarAviso), nameof(MostrarVencido), nameof(MostrarImportar))]
    private EstadoDeLaTarjeta _estado;

    /// <summary>Si hay un certificado predeterminado que sirva para firmar (no vencido).</summary>
    public bool HayCertificado => Estado is EstadoDeLaTarjeta.Vigente or EstadoDeLaTarjeta.VencePronto;

    /// <summary>Vence pronto: el icono y la línea van en ámbar.</summary>
    public bool VencePronto => Estado == EstadoDeLaTarjeta.VencePronto;

    /// <summary>El predeterminado está vencido: se muestra igual, con su estado, e invita a importar o elegir otro.</summary>
    public bool Vencido => Estado == EstadoDeLaTarjeta.Vencido;

    /// <summary>El icono que se ve: vigente, aviso, vencido o importar (sin certificado). Solo uno a la vez.</summary>
    public bool MostrarVigente => Estado == EstadoDeLaTarjeta.Vigente;

    public bool MostrarAviso => Estado == EstadoDeLaTarjeta.VencePronto;

    public bool MostrarVencido => Estado == EstadoDeLaTarjeta.Vencido;

    public bool MostrarImportar => Estado == EstadoDeLaTarjeta.SinCertificado;

    /// <summary>El titular, «María Pérez Díaz · vencido» o «Sin certificado predeterminado».</summary>
    [ObservableProperty]
    private string _titular = string.Empty;

    /// <summary>«Vigente hasta mar. 2028», «Vence pronto · hasta mar. 2028» o la invitación a importar (o elegir otro).</summary>
    [ObservableProperty]
    private string _linea = string.Empty;

    /// <summary>«Vigente», «Vence pronto» o «Vencido»; vacío sin certificado.</summary>
    [ObservableProperty]
    private string _palabra = string.Empty;

    /// <summary>El titular como lo dice la Mesa de Android: «Importa tu certificado» sin certificado.</summary>
    [ObservableProperty]
    private string _titularMovil = string.Empty;

    /// <summary>La palabra en negrita de la línea de Android: «Vence pronto»; vacía en los demás estados.</summary>
    [ObservableProperty]
    private string _palabraMovil = string.Empty;

    /// <summary>
    /// Lo que sigue a <see cref="PalabraMovil"/> en la línea de Android: «Vigente hasta mar. 2028», « · quedan 9 días»,
    /// la invitación a elegir otro si está vencido o «Lo necesitas para firmar».
    /// </summary>
    [ObservableProperty]
    private string _restoMovil = string.Empty;

    /// <summary>Los días que quedan hasta que venza, si vence pronto; 0 en los demás estados.</summary>
    [ObservableProperty]
    private int _diasQueQuedan;

    /// <summary>El nombre que leen los lectores de pantalla.</summary>
    [ObservableProperty]
    private string _accesible = string.Empty;

    /// <summary>Vuelve a leer el predeterminado. Lo llama sola cada vez que cambian los certificados recordados.</summary>
    public void Actualizar()
    {
        if (_gestion.Predeterminado() is not { } certificado)
        {
            Titular = Textos.Tarjeta_SinCertificado;
            Linea = Textos.Tarjeta_Invitacion;
            Palabra = string.Empty;
            Accesible = Textos.Tarjeta_AccesibleSinCertificado;
            (TitularMovil, PalabraMovil, RestoMovil, DiasQueQuedan) =
                (Textos.Movil_TarjetaImporta, string.Empty, Textos.Movil_TarjetaNecesario, 0);
            Estado = EstadoDeLaTarjeta.SinCertificado;
            return;
        }

        var datos = certificado.Datos;
        var hasta = FechasEnEspanol.MesCorto(datos.ValidoHasta);
        (Titular, Linea, Palabra) = certificado.Estado switch
        {
            EstadoDeCertificado.Vigente => (
                datos.Titular, Formato.Aplicar(Textos.Tarjeta_Vigente, hasta), Textos.Certificados_PalabraVigente),
            EstadoDeCertificado.VencePronto => (
                datos.Titular, Formato.Aplicar(Textos.Tarjeta_VencePronto, hasta), Textos.Certificados_PalabraVencePronto),
            _ => (
                Formato.Aplicar(Textos.Certificados_EtiquetaVencido, datos.Titular), Textos.Tarjeta_ElegirOtro,
                Textos.Certificados_PalabraVencido),
        };
        Accesible = EtiquetaDelCertificado.De(certificado.Estado, datos).Accesible;
        var dias = certificado.Estado == EstadoDeCertificado.VencePronto
            ? Math.Max(1, (int)Math.Ceiling((datos.ValidoHasta - _reloj.Ahora).TotalDays))
            : 0;
        (TitularMovil, PalabraMovil, RestoMovil, DiasQueQuedan) = certificado.Estado switch
        {
            EstadoDeCertificado.Vigente => (datos.Titular, string.Empty, Linea, 0),
            EstadoDeCertificado.VencePronto => (
                datos.Titular, Palabra,
                dias == 1 ? Textos.Movil_TarjetaQueda : Formato.Aplicar(Textos.Movil_TarjetaQuedan, dias), dias),
            _ => (Titular, string.Empty, Linea, 0),
        };
        Estado = certificado.Estado switch
        {
            EstadoDeCertificado.Vigente => EstadoDeLaTarjeta.Vigente,
            EstadoDeCertificado.VencePronto => EstadoDeLaTarjeta.VencePronto,
            _ => EstadoDeLaTarjeta.Vencido,
        };
    }

    /// <summary>
    /// Pulsar la tarjeta: Mis certificados si hay un predeterminado (también vencido: allí se añade otro o se elige otro por
    /// defecto); si no, Importar.
    /// </summary>
    [RelayCommand]
    private Task AbrirAsync() => Estado == EstadoDeLaTarjeta.SinCertificado
        ? _navegacion().NavigateTo<ImportarCertificadoViewModel>()
        : _navegacion().IrADestinoAsync(DestinoPrincipal.MisCertificados);
}

/// <summary>Lo que muestra la tarjeta del certificado.</summary>
public enum EstadoDeLaTarjeta { SinCertificado, Vigente, VencePronto, Vencido }
