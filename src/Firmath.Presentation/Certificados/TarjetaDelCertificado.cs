// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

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

    public TarjetaDelCertificado(GestionarCertificados gestion, Func<INavigationService> navegacion)
    {
        _gestion = gestion;
        _navegacion = navegacion;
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
