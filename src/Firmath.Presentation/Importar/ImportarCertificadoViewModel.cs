// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Importar;

/// <summary>En qué punto está la importación del certificado.</summary>
public enum FaseDeImportacion
{
    /// <summary>Zona de arrastre y botón para elegir el archivo.</summary>
    ElegirArchivo,

    /// <summary>Archivo elegido; falta la contraseña.</summary>
    EscribirContrasena,

    /// <summary>Certificado abierto: se muestra la tarjeta "Certificado listo".</summary>
    Listo,
}

/// <summary>Parámetro de Importar cuando el certificado ya llegó (con Compartir → FIRMATH).</summary>
/// <param name="Ruta">La copia local del archivo recibido.</param>
public sealed record CertificadoRecibido(string Ruta);

/// <summary>Parámetro de Importar cuando el usuario pidió firmar con otro certificado desde Confirmar.</summary>
/// <param name="Pdf">El PDF que se estaba firmando, al que se vuelve al terminar.</param>
public sealed record CertificateSwitchRequest(PdfParaFirmar Pdf);

/// <summary>
/// Importar certificado. El certificado se abre para comprobarlo y mostrar sus datos, pero solo se
/// recuerda al pulsar Continuar (en esta sesión y, si la casilla sigue marcada, en el equipo), y sin la contraseña. Recibe como parámetro la ruta del PDF
/// que se quería firmar (o nada), para seguir con él al terminar.
/// </summary>
public sealed partial class ImportarCertificadoViewModel(
    ImportarCertificado importar,
    CrearApariencia apariencia,
    GestionarCertificados gestion,
    CertificadoEnSesion sesion,
    IFilePicker selector,
    IDispatcher despachador,
    INavigationService navegacion,
    Colocar.ContinuarConElPdf continuar,
    ITextosDeCertificados textos,
    Inicio.AbrirParaFirmar abrirParaFirmar) : ObservableObject, INavegable
{
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");

    private byte[]? _pkcs12;
    private DatosDelCertificado? _datos;
    private PdfParaFirmar? _pdfPendiente;
    private Inicio.PdfTrasLaPrimeraVez? _pdfTrasLaPrimeraVez;

    /// <summary>La petición de Confirmar con «Elegir otro certificado», o null si no llegamos desde allí.</summary>
    private CertificateSwitchRequest? _switchRequest;

    public string Etapa { get; } = Textos.Importar_Etapa;

    public string Titulo { get; } = Textos.Importar_Titulo;

    public string Indicacion { get; } = Textos.Importar_Indicacion;

    public string ZonaTitulo { get; } = Textos.Importar_ZonaTitulo;

    public string ZonaAntes { get; } = Textos.Importar_ZonaAntes;

    public string ZonaElegir { get; } = Textos.Importar_ZonaElegir;

    public string ZonaDespues { get; } = Textos.Importar_ZonaDespues;

    public string ZonaSoltar { get; } = Textos.Mesa_Soltar;

    public string PideContrasena { get; } = Textos.Importar_PideContrasena;

    public string ElegirOtroTexto { get; } = Textos.Importar_ElegirOtro;

    public string ContrasenaEtiqueta { get; } = Textos.Importar_ContrasenaEtiqueta;

    public string ContrasenaAyuda { get; } = Textos.Contrasena_Ayuda;

    public string AbrirCertificadoTexto { get; } = Textos.Importar_Abrir;

    public string ErrorDeContrasenaPalabra { get; } = Textos.Error_PalabraContrasenaIncorrecta;

    public string ErrorDeContrasenaSalida { get; } = Textos.Salida_VolverAEscribirla;

    public string ListoTitulo { get; } = Textos.Importar_ListoTitulo;

    public string EtiquetaTitular { get; } = Textos.Importar_EtiquetaTitular;

    public string EtiquetaEmisor { get; } = Textos.Importar_EtiquetaEmisor;

    public string EtiquetaValidoHasta { get; } = Textos.Importar_EtiquetaValidoHasta;

    public string EtiquetaTipo { get; } = Textos.Importar_EtiquetaTipo;

    public string RecordarTexto { get; } = textos.Recordar;

    public string RecordarAyuda { get; } = textos.RecordarAyuda;

    public string AtrasTexto { get; } = Textos.Importar_Atras;

    public string ContinuarTexto { get; } = Textos.Importar_Continuar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraZona), nameof(MuestraContrasena), nameof(MuestraTarjeta), nameof(PuedeContinuar))]
    [NotifyCanExecuteChangedFor(nameof(ContinuarCommand))]
    private FaseDeImportacion _fase = FaseDeImportacion.ElegirArchivo;

    [ObservableProperty]
    private string? _nombreDelArchivo;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AbrirCertificadoCommand))]
    private string _contrasena = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayErrorDeContrasena))]
    private string? _errorDeContrasena;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayErrorDelArchivo))]
    private string? _errorDelArchivo;

    /// <summary>El título del error del archivo ("Certificado vencido o revocado"); vacío si no tiene.</summary>
    [ObservableProperty]
    private string _errorDelArchivoPalabra = string.Empty;

    /// <summary>El botón de salida del error del archivo ("Elegir otro certificado"); vacío si no tiene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HaySalidaDelArchivo))]
    private string _errorDelArchivoSalida = string.Empty;

    /// <summary>Pide el foco para el campo de contraseña; la vista lo pone a false al atenderlo.</summary>
    [ObservableProperty]
    private bool _enfocarContrasena;

    /// <summary>Recordar el certificado en este equipo (cifrado; la contraseña nunca se guarda). Viene marcada.</summary>
    [ObservableProperty]
    private bool _recordar = true;

    [ObservableProperty]
    private string _titular = string.Empty;

    [ObservableProperty]
    private string _emisor = string.Empty;

    [ObservableProperty]
    private string _validoHasta = string.Empty;

    [ObservableProperty]
    private string _tipo = string.Empty;

    public bool MuestraZona => Fase == FaseDeImportacion.ElegirArchivo;

    public bool MuestraContrasena => Fase == FaseDeImportacion.EscribirContrasena;

    public bool MuestraTarjeta => Fase == FaseDeImportacion.Listo;

    public bool HayErrorDeContrasena => !string.IsNullOrEmpty(ErrorDeContrasena);

    public bool HayErrorDelArchivo => !string.IsNullOrEmpty(ErrorDelArchivo);

    public bool HaySalidaDelArchivo => !string.IsNullOrEmpty(ErrorDelArchivoSalida);

    /// <summary>Continuar solo está activo con el certificado abierto.</summary>
    public bool PuedeContinuar => Fase == FaseDeImportacion.Listo;

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        if (parametro is CertificadoRecibido recibido)
        {
            // Llegó con Compartir → FIRMATH: se salta la elección y se pide la contraseña.
            return AbrirArchivoAsync(recibido.Ruta);
        }

        _pdfTrasLaPrimeraVez = null;
        _switchRequest = null;
        _pdfPendiente = null;
        switch (parametro)
        {
            case CertificateSwitchRequest request:
                _switchRequest = request;
                _pdfPendiente = request.Pdf;
                break;
            case Inicio.PdfTrasLaPrimeraVez trasLaPrimeraVez:
                _pdfTrasLaPrimeraVez = trasLaPrimeraVez;
                break;
            case PdfParaFirmar pdf:
                _pdfPendiente = pdf;
                break;
            case string ruta:
                _pdfPendiente = new PdfParaFirmar(ruta);
                break;
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task ElegirArchivoAsync()
    {
        if (await selector.ElegirCertificadoAsync().ConfigureAwait(true) is { } ruta)
        {
            await AbrirArchivoAsync(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>Toma el archivo elegido o soltado en la zona y pide su contraseña.</summary>
    public async Task AbrirArchivoAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        ErrorDelArchivo = null;
        ErrorDeContrasena = null;
        Contrasena = string.Empty;
        try
        {
            _pkcs12 = await File.ReadAllBytesAsync(ruta).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _pkcs12 = null;
            NombreDelArchivo = null;
            Fase = FaseDeImportacion.ElegirArchivo;
            MostrarErrorDelArchivo(ErrorDeCertificado.ArchivoNoValido);
            return;
        }

        NombreDelArchivo = Path.GetFileName(ruta);
        Fase = FaseDeImportacion.EscribirContrasena;
    }

    private bool PuedeAbrirCertificado() => _pkcs12 is not null && Contrasena.Length > 0;

    [RelayCommand(CanExecute = nameof(PuedeAbrirCertificado))]
    private async Task AbrirCertificadoAsync()
    {
        var bytes = _pkcs12!;
        var contrasena = Contrasena;
        ErrorDeContrasena = null;
        ErrorDelArchivo = null;

        // Abrir un .p12 es trabajo de CPU: fuera del hilo de la interfaz.
        var resultado = await Task.Run(() => importar.Ejecutar(bytes, contrasena)).ConfigureAwait(true);
        await despachador.InvokeAsync(() => Aplicar(resultado)).ConfigureAwait(true);
    }

    private void Aplicar(ResultadoDeImportacion resultado)
    {
        if (resultado.Error is { } error)
        {
            if (error == ErrorDeCertificado.ContrasenaIncorrecta)
            {
                ErrorDeContrasena = Textos.Contrasena_Incorrecta;
            }
            else
            {
                MostrarErrorDelArchivo(error);
            }

            return;
        }

        // Solo hacen falta los datos visibles: la clave se libera y la contraseña se olvida.
        resultado.Certificado!.Dispose();
        _datos = resultado.Datos!;
        Contrasena = string.Empty;
        Titular = _datos.Titular;
        Emisor = _datos.Emisor;
        ValidoHasta = _datos.ValidoHasta.ToLocalTime().ToString("d 'de' MMMM 'de' yyyy", Espanol);
        Tipo = _datos.Tipo switch
        {
            TipoDeTitular.PersonaNatural => Textos.Tipo_PersonaNatural,
            TipoDeTitular.PersonaJuridica => Textos.Tipo_PersonaJuridica,
            _ => Textos.Tipo_SinDeterminar,
        };
        Fase = FaseDeImportacion.Listo;
    }

    /// <summary>Muestra el error del archivo con su título, su frase y su salida, según la tabla de estados de error.</summary>
    private void MostrarErrorDelArchivo(ErrorDeCertificado error)
    {
        var descripcion = ConfirmarViewModel.Describir(error);
        ErrorDelArchivo = descripcion.Frase;
        ErrorDelArchivoPalabra = descripcion.Palabra;
        ErrorDelArchivoSalida = ConfirmarViewModel.TextoDeSalida(descripcion.Salida);
    }

    partial void OnErrorDelArchivoChanged(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            ErrorDelArchivoPalabra = string.Empty;
            ErrorDelArchivoSalida = string.Empty;
        }
    }

    /// <summary>"Elegir otro certificado": la salida del error del archivo abre el selector de nuevo.</summary>
    [RelayCommand]
    private Task SalidaDelArchivoAsync() => ElegirArchivoAsync();

    [RelayCommand]
    private void ElegirOtro()
    {
        _pkcs12 = null;
        _datos = null;
        NombreDelArchivo = null;
        Contrasena = string.Empty;
        ErrorDeContrasena = null;
        ErrorDelArchivo = null;
        Fase = FaseDeImportacion.ElegirArchivo;
    }

    [RelayCommand(CanExecute = nameof(PuedeContinuar))]
    private async Task ContinuarAsync()
    {
        // Lo que la sesión usa tiene que coincidir con lo que la tarjeta muestra como predeterminado.
        CertificadoListado? otroPredeterminado = null;
        if (Recordar)
        {
            try
            {
                gestion.Recordar(_pkcs12!, _datos!);
                var usable = gestion.UsableDefault();
                if (_switchRequest is null && usable is { } otro && otro.Datos.Huella != _datos!.Huella)
                {
                    // Ya hay un predeterminado vigente y no se pidió firmar con este: la sesión sigue con él; este solo se guarda.
                    otroPredeterminado = otro;
                }
                else
                {
                    // Se pidió firmar con este (Elegir otro certificado), o no hay predeterminado vigente: este pasa a serlo.
                    gestion.MarcarPredeterminado(_datos!.Huella);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ErrorDelArchivo = textos.ErrorAlGuardar;
                return;
            }
        }

        if (otroPredeterminado is { } predeterminado)
        {
            sesion.Elegir(predeterminado.Guardado.Pkcs12, predeterminado.Datos);
        }
        else
        {
            sesion.Elegir(_pkcs12!, _datos!);
        }

        // Con un PDF esperando se sigue con él; sin firma creada todavía, se pasa a crearla (2 de 2), con el PDF de la
        // configuración inicial si lo hay; si no, se vuelve a donde se estaba.
        if (_pdfPendiente is { } pdf)
        {
            await continuar.EjecutarAsync(pdf).ConfigureAwait(true);
        }
        else if (apariencia.Actual() is null)
        {
            await navegacion.NavigateTo<CrearFirmaViewModel>(_pdfTrasLaPrimeraVez).ConfigureAwait(true);
        }
        else if (_pdfTrasLaPrimeraVez is { } trasLaPrimeraVez)
        {
            await abrirParaFirmar.AbrirAsync(trasLaPrimeraVez.Ruta).ConfigureAwait(true);
        }
        else
        {
            await navegacion.VolverAsync().ConfigureAwait(true);
        }
    }

    /// <summary>"Volver a escribirla": limpia la contraseña y pide el foco para el campo.</summary>
    [RelayCommand]
    private void VolverAEscribirContrasena()
    {
        Contrasena = string.Empty;
        ErrorDeContrasena = null;
        EnfocarContrasena = true;
    }

    [RelayCommand]
    private Task AtrasAsync() => navegacion.VolverAsync();
}
