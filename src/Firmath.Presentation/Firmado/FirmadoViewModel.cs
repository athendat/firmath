// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Firmado;

/// <summary>Lo que Firmado cuenta del documento recién firmado.</summary>
/// <param name="RutaDelFirmado">Dónde quedó el firmado (puede llevar «(2)» si el nombre ya existía).</param>
/// <param name="Titular">El titular del certificado con el que se firmó.</param>
/// <param name="Hora">La hora del equipo al firmar.</param>
/// <param name="Carpeta">La carpeta tal como se le muestra al usuario.</param>
/// <param name="Pagina">La página de la firma visible, o null si la firma es invisible.</param>
public sealed record ResumenDeFirmado(string RutaDelFirmado, string Titular, DateTimeOffset Hora, string Carpeta, int? Pagina)
{
    /// <summary>El nombre del archivo, si no se deduce de la ruta (en Android, una URI de MediaStore).</summary>
    public string? Nombre { get; init; }

    /// <summary>Se pidió el sello de tiempo y la TSA falló: se firmó igual, sin sello, y Firmado lo avisa.</summary>
    public bool SinSelloDeTiempo { get; init; }
}

/// <summary>
/// Firmado: cierra el flujo. Al llegar, la pila se vacía hasta la Mesa, así que Atrás no vuelve a Confirmar.
/// Al llegar, el firmado entra en "Firmados hace poco". "Compartir" solo existe donde la plataforma registra
/// <see cref="IShareService"/> (Android).
/// </summary>
public sealed partial class FirmadoViewModel(
    ILanzadorDeArchivos lanzador,
    INavigationService navegacion,
    IRecentDocumentsStore almacenDeRecientes,
    IShareService? compartir = null)
    : ObservableObject, INavegable, IVaciaLaPila
{
    private string _ruta = string.Empty;

    public string Titulo { get; } = Textos.Firmado_Titulo;

    public string SelloPalabra { get; } = Textos.Firmado_SelloPalabra;

    public string SelloComplemento { get; } = Textos.Firmado_SelloComplemento;

    public string Garantia { get; } = Textos.Firmado_Garantia;

    public string AbrirPdfTexto { get; } = Textos.Firmado_AbrirPdf;

    public string MostrarEnCarpetaTexto { get; } = Textos.Firmado_MostrarEnCarpeta;

    public string FirmarOtroTexto { get; } = Textos.Firmado_FirmarOtro;

    public string Nota { get; } = Textos.Firmado_Nota;

    /// <summary>"Firmado sin sello de tiempo: la hora es la de tu equipo." (en ámbar, con icono).</summary>
    public string AvisoDeSello { get; } = Textos.Revocacion_FirmadoSinSello;

    /// <summary>Si Firmado avisa de que no se pudo obtener el sello de tiempo.</summary>
    [ObservableProperty]
    private bool _hayAvisoDeSello;

    /// <summary>Si se puede compartir el firmado con otra app.</summary>
    public bool PuedeCompartir => compartir is not null;

    [ObservableProperty]
    private string _nombreDelArchivo = string.Empty;

    [ObservableProperty]
    private string _detalle = string.Empty;

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        var resumen = (ResumenDeFirmado)parametro!;
        _ruta = resumen.RutaDelFirmado;
        HayAvisoDeSello = resumen.SinSelloDeTiempo;
        NombreDelArchivo = resumen.Nombre ?? Path.GetFileName(_ruta);
        Detalle = Formato.Aplicar(
            Textos.Firmado_Detalle,
            resumen.Carpeta,
            resumen.Titular,
            resumen.Hora.ToString("dd/MM/yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        almacenDeRecientes.Guardar(PoliticaDeRecientes.Anadir(
            almacenDeRecientes.Leer(),
            new RecienteDeFirmado(resumen.RutaDelFirmado, NombreDelArchivo, resumen.Pagina, resumen.Hora)));
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task AbrirPdfAsync() => lanzador.AbrirAsync(_ruta);

    [RelayCommand(CanExecute = nameof(PuedeCompartir))]
    private Task CompartirAsync() => compartir!.CompartirAsync(_ruta);

    [RelayCommand]
    private Task MostrarEnCarpetaAsync() => lanzador.MostrarEnCarpetaAsync(_ruta);

    [RelayCommand]
    private Task FirmarOtroAsync() => navegacion.VolverALaMesaAsync();
}
