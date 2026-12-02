// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Legal;

/// <summary>
/// «Antes de empezar»: la aceptación de los Términos y condiciones, la Política de privacidad y el Descargo de
/// responsabilidad. Se ve antes que cualquier otra pantalla la primera vez y cada vez que una versión nueva de la app
/// trae textos nuevos. Hasta aceptarlos no se puede volver a la Mesa. Puede recibir un <see cref="PdfTrasLaPrimeraVez"/> o un <see cref="CertificadoRecibido"/>
/// (llegó desde fuera de la app) y sigue con él al aceptar.
/// </summary>
public sealed partial class AceptacionViewModel(
    INavigationService navegacion,
    ControlDeAceptacion control,
    PrimeraPantalla primeraPantalla,
    AbrirParaFirmar abrirParaFirmar,
    RecibirArchivo recibirArchivo,
    IAbridorDeEnlaces enlaces) : ObservableObject, INavegable, IBloqueaVolver
{
    private PdfTrasLaPrimeraVez? _pdf;
    private CertificadoRecibido? _certificado;

    public string Titulo { get; } = Textos.Aceptacion_Titulo;

    /// <summary>«FIRMATH es gratuita y de código abierto…», o el aviso de textos actualizados si ya se aceptaron otros.</summary>
    public string Cuerpo => control.HayUnaAnterior
        ? Formato.Aplicar(Textos.Aceptacion_CuerpoActualizado, TextosLegales.Version)
        : Textos.Aceptacion_Cuerpo;

    public string TerminosTexto { get; } = Textos.Aceptacion_Terminos;

    public string PrivacidadTexto { get; } = Textos.Aceptacion_Privacidad;

    public string DescargoTexto { get; } = Textos.Aceptacion_Descargo;

    /// <summary>Que los tres textos se abren en firmath.cu, en el navegador.</summary>
    public string DondeSeLeen { get; } = Textos.Aceptacion_DondeSeLeen;

    /// <summary>El texto de la casilla, con la versión de los textos.</summary>
    public string CasillaTexto { get; } = Formato.Aplicar(Textos.Aceptacion_Casilla, TextosLegales.Version);

    public string AceptarTexto { get; } = Textos.Aceptacion_Aceptar;

    /// <summary>La casilla «He leído y acepto…». Empieza sin marcar.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AceptarCommand))]
    private bool _acepto;

    /// <inheritdoc />
    public bool BloqueaVolver => !control.EstaAceptada;

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        _pdf = parametro as PdfTrasLaPrimeraVez;
        _certificado = parametro as CertificadoRecibido;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task VerTerminosAsync() => enlaces.AbrirAsync(TextosLegales.Terminos);

    [RelayCommand]
    private Task VerPrivacidadAsync() => enlaces.AbrirAsync(TextosLegales.Privacidad);

    [RelayCommand]
    private Task VerDescargoAsync() => enlaces.AbrirAsync(TextosLegales.Descargo);

    /// <summary>Guarda la aceptación y sigue: con lo que esperaba (un PDF o un certificado), o con la pantalla que toque sobre la Mesa.</summary>
    [RelayCommand(CanExecute = nameof(Acepto))]
    private async Task AceptarAsync()
    {
        try
        {
            control.Aceptar();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si no se puede guardar, se sigue igual: la próxima vez que se abra la app se volverá a pedir.
        }

        if (_pdf is { } pdf)
        {
            await abrirParaFirmar.AbrirAsync(pdf.Ruta).ConfigureAwait(true);
            return;
        }

        if (_certificado is { } certificado)
        {
            // Ya aceptados, RecibirArchivo lo lleva a la Mesa y abre Importar con él.
            await recibirArchivo.RecibirAsync(certificado.Ruta).ConfigureAwait(true);
            return;
        }

        await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
        await primeraPantalla.MostrarAsync().ConfigureAwait(true);
    }
}
