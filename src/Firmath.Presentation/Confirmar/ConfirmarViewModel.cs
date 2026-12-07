// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Confirmar;

/// <summary>Qué hace el botón de salida del error que se muestra en pantalla.</summary>
public enum SalidaDeError
{
    Ninguna,
    ElegirCertificado,
    ElegirPdf,
    EscribirContrasenaPdf,
    ElegirCarpeta,
    Reintentar,

    /// <summary>En el teléfono, la carpeta no se elige: se quita el error y se vuelve a firmar.</summary>
    IntentarDeNuevo,
}

/// <summary>Si un error es un fallo (lacre) o un aviso que se puede arreglar (ámbar).</summary>
public enum GravedadDeError
{
    Error,
    Aviso,
}

/// <summary>
/// Confirmar ("Paso 3 de 3"): resumen, contraseña del certificado (que se escribe en cada firma y no se
/// guarda), nombre del firmado y firma invisible. Recibe como parámetro la ruta del PDF.
/// </summary>
public sealed partial class ConfirmarViewModel(
    ImportarCertificado importar,
    GestionarCertificados gestion,
    FirmarDocumento firmar,
    CertificadoEnSesion sesion,
    IRutasDeUsuario rutas,
    IFilePicker selector,
    IDispatcher despachador,
    IClock reloj,
    INavigationService navegacion,
    ISettingsStore almacen,
    IGuardadoDeFirmados guardado,
    CrearApariencia apariencias,
    IAppearanceRenderer renderizador) : ObservableObject, INavegable, IPasoDeLaFirma
{
    private string _rutaPdf = string.Empty;
    private PdfParaFirmar _pdf = new(string.Empty);
    private SalidaDeError _salida;

    public string Etapa { get; } = Textos.Confirmar_Etapa;

    /// <inheritdoc />
    public int NumeroDePaso => 3;

    public string Titulo { get; } = Textos.Confirmar_Titulo;

    public string Indicacion { get; } = Textos.Confirmar_Indicacion;

    public string CertificadoEtiqueta { get; } = Textos.Confirmar_CertificadoEtiqueta;

    public string ElegirOtroTexto { get; } = Textos.Importar_ElegirOtro;

    public string ContrasenaEtiqueta { get; } = Textos.Confirmar_ContrasenaEtiqueta;

    public string ContrasenaAyuda { get; } = Textos.Contrasena_Ayuda;

    public string ContrasenaPdfEtiqueta { get; } = Textos.Confirmar_ContrasenaPdfEtiqueta;

    public string GuardarComoEtiqueta { get; } = Textos.Confirmar_GuardarComo;

    public string AtrasTexto { get; } = Textos.Confirmar_Atras;

    public string ErrorDeContrasenaPalabra { get; } = Textos.Error_PalabraContrasenaIncorrecta;

    public string ErrorDeContrasenaSalida { get; } = Textos.Salida_VolverAEscribirla;

    /// <summary>El nombre del PDF que se firma (cabecera móvil y franja de pasos de Windows).</summary>
    [ObservableProperty]
    private string _nombreDelDocumento = string.Empty;

    [ObservableProperty]
    private string _resumen = string.Empty;

    /// <summary>"Cambiar", junto al resumen: vuelve a Colocar.</summary>
    public string CambiarTexto { get; } = Textos.Colocar_Cambiar;

    /// <summary>Si se llegó desde Colocar y se puede volver allí a cambiar la página o la firma invisible.</summary>
    [ObservableProperty]
    private bool _puedeCambiarColocacion;

    /// <summary>El PNG de la apariencia guardada, junto al resumen, si la firma es visible.</summary>
    [ObservableProperty]
    private byte[]? _aparienciaPng;

    [ObservableProperty]
    private string _certificadoLinea = string.Empty;

    [ObservableProperty]
    private string _vigencia = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeFirmar))]
    [NotifyCanExecuteChangedFor(nameof(FirmarCommand))]
    private string _contrasena = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayErrorDeContrasena))]
    private string? _errorDeContrasena;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeFirmar))]
    [NotifyCanExecuteChangedFor(nameof(FirmarCommand))]
    private string _contrasenaPdf = string.Empty;

    /// <summary>Si hay que pedir la contraseña de apertura del PDF.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeFirmar))]
    [NotifyCanExecuteChangedFor(nameof(FirmarCommand))]
    private bool _pideContrasenaPdf;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeFirmar))]
    [NotifyCanExecuteChangedFor(nameof(FirmarCommand))]
    private string _nombreDelFirmado = string.Empty;

    [ObservableProperty]
    private string _carpetaAmigable = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeFirmar), nameof(TextoDelBoton))]
    [NotifyCanExecuteChangedFor(nameof(FirmarCommand))]
    private bool _firmando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string? _errorFrase;

    [ObservableProperty]
    private string _errorPalabra = string.Empty;

    [ObservableProperty]
    private GravedadDeError _errorGravedad = GravedadDeError.Error;

    [ObservableProperty]
    private string _errorSalida = string.Empty;

    /// <summary>Pide el foco para la contraseña del certificado; la vista lo pone a false al atenderlo.</summary>
    [ObservableProperty]
    private bool _enfocarContrasena;

    private string CarpetaDelFirmado { get; set; } = string.Empty;

    public string GuardarAyuda => Formato.Aplicar(Textos.Confirmar_GuardarAyuda, CarpetaAmigable);

    public bool HayErrorDeContrasena => !string.IsNullOrEmpty(ErrorDeContrasena);

    public bool HayError => !string.IsNullOrEmpty(ErrorFrase);

    /// <summary>"Firmar documento", o "Firmando…" mientras se firma.</summary>
    public string TextoDelBoton => Firmando ? Textos.Confirmar_Firmando : Textos.Confirmar_Firmar;

    /// <summary>Firmar solo está activo con contraseña, un nombre válido y sin otra firma en curso.</summary>
    public bool PuedeFirmar =>
        !Firmando
        && Contrasena.Length > 0
        && (!PideContrasenaPdf || ContrasenaPdf.Length > 0)
        && NombreValido(NombreDelFirmado);

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        var pdf = PdfParaFirmar.Desde(parametro);
        _pdf = pdf;
        _rutaPdf = pdf.Ruta;
        PuedeCambiarColocacion = navegacion.Pila.Contains(typeof(Colocar.ColocarViewModel));
        AparienciaPng = pdf.Colocacion is null ? null : apariencias.Actual()?.Png;
        if (pdf.ContrasenaPdf is not null)
        {
            // La contraseña que se escribió al abrir el PDF llega aquí: se usa para firmar, sin guardarla.
            ContrasenaPdf = pdf.ContrasenaPdf;
            PideContrasenaPdf = true;
        }

        var datos = sesion.Datos!;
        var nombre = Path.GetFileName(_rutaPdf);
        NombreDelDocumento = nombre;
        Resumen = pdf.Colocacion is { } colocacion
            ? Formato.Aplicar(Textos.Colocar_ResumenConPagina, nombre, colocacion.Pagina, datos.Titular)
            : Formato.Aplicar(Textos.Confirmar_ResumenInvisible, nombre, datos.Titular);
        CertificadoLinea = Formato.Aplicar(Textos.Confirmar_CertificadoLinea, datos.Titular, datos.Emisor);
        Vigencia = Formato.Aplicar(Textos.Confirmar_Vigente, datos.ValidoHasta.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        // El sufijo y la carpeta vienen de Ajustes.
        var ajustes = almacen.CargarOPredeterminados(rutas.CarpetaDeFirmados);
        NombreDelFirmado = Path.GetFileNameWithoutExtension(_rutaPdf) + ajustes.SufijoDelFirmado + ".pdf";
        CambiarCarpeta(ajustes.CarpetaDeFirmados);
        return Task.CompletedTask;
    }

    private void CambiarCarpeta(string carpeta)
    {
        CarpetaDelFirmado = carpeta;
        CarpetaAmigable = string.Equals(carpeta, rutas.CarpetaDeFirmados, StringComparison.OrdinalIgnoreCase)
            ? (guardado.EnElTelefono ? Textos.Movil_CarpetaDeFirmados : Textos.Confirmar_CarpetaPorDefecto)
            : carpeta;
        OnPropertyChanged(nameof(GuardarAyuda));
    }

    private static bool NombreValido(string nombre) =>
        !string.IsNullOrWhiteSpace(nombre)
        && nombre.IndexOfAny(NombresDeArchivo.Invalidos) < 0
        && Path.GetFileNameWithoutExtension(nombre).Trim().Length > 0;

    [RelayCommand(CanExecute = nameof(PuedeFirmar))]
    private async Task FirmarAsync()
    {
        Firmando = true;
        LimpiarErrores();
        var contrasena = Contrasena;
        var contrasenaPdf = PideContrasenaPdf ? ContrasenaPdf : null;
        var nombre = NombreDelFirmado.Trim();
        if (!nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            nombre += ".pdf";
        }

        var destino = Path.Combine(CarpetaDelFirmado, nombre);
        var pkcs12 = sesion.Pkcs12!;
        var rutaPdf = _rutaPdf;
        var ajustes = almacen.CargarOPredeterminados(rutas.CarpetaDeFirmados);
        var colocacion = _pdf.Colocacion;
        try
        {
            byte[]? png = null;
            if (colocacion is not null && (png = await GenerarAparienciaAsync().ConfigureAwait(true)) is null)
            {
                return;
            }

            // Firmar es trabajo de CPU y de disco: fuera del hilo de la interfaz.
            var intento = await Task.Run(() => IntentarAsync(pkcs12, contrasena, rutaPdf, destino, contrasenaPdf, ajustes, colocacion, png)).ConfigureAwait(true);
            ResumenDeFirmado? resumen = null;
            await despachador.InvokeAsync(() => resumen = Aplicar(intento)).ConfigureAwait(true);
            if (resumen is not null)
            {
                await navegacion.NavigateTo<FirmadoViewModel>(resumen).ConfigureAwait(true);
            }
        }
        finally
        {
            // La contraseña no se guarda: ni tras firmar ni tras un error.
            Contrasena = string.Empty;
            ContrasenaPdf = string.Empty;
            Firmando = false;
        }
    }

    /// <summary>
    /// El PNG de la apariencia guardada, dibujado ahora para que la fecha y la hora sean las de la firma. Si la
    /// plataforma no puede dibujarlo, el error se muestra aquí y no se firma.
    /// </summary>
    private async Task<byte[]?> GenerarAparienciaAsync()
    {
        try
        {
            if (apariencias.Actual() is { } apariencia)
            {
                return await renderizador.GenerarPngAsync(
                    LineasDeApariencia.Solicitud(apariencia, sesion.Datos?.Titular, reloj.Ahora)).ConfigureAwait(true);
            }
        }
#pragma warning disable CA1031 // El motor de dibujo de cada plataforma puede fallar de muchas formas; todas se explican en pantalla.
        catch (Exception)
#pragma warning restore CA1031
        {
        }

        MostrarError(new DescripcionDeError(string.Empty, GravedadDeError.Error, Textos.CrearFirma_ErrorGenerar, SalidaDeError.Ninguna));
        return null;
    }

    /// <summary>Palabra, gravedad, frase y salida de un error mostrado en la pantalla.</summary>
    internal sealed record DescripcionDeError(string Palabra, GravedadDeError Gravedad, string Frase, SalidaDeError Salida);

    /// <summary>La tabla de estados de error del diseño: palabra, gravedad, frase y salida de cada error de firma.</summary>
    internal static DescripcionDeError Describir(ErrorDeFirma error) => Describir(error, enElTelefono: false);

    /// <summary>
    /// La tabla de errores según dónde acaba el firmado. En el teléfono no se elige carpeta: los errores al guardar
    /// salen con "Intentar de nuevo", y el disco lleno es "Sin espacio en el teléfono".
    /// </summary>
    internal static DescripcionDeError Describir(ErrorDeFirma error, bool enElTelefono) => (error, enElTelefono) switch
    {
        (ErrorDeFirma.SinEspacio, true) => new(Textos.Movil_PalabraSinEspacio, GravedadDeError.Error, Textos.Movil_ErrorSinEspacio, SalidaDeError.IntentarDeNuevo),
        (ErrorDeFirma.SinPermisoParaGuardar, true) => Describir(error, enElTelefono: false) with { Salida = SalidaDeError.IntentarDeNuevo },
        _ => DescribirEnEscritorio(error),
    };

    private static DescripcionDeError DescribirEnEscritorio(ErrorDeFirma error) => error switch
    {
        ErrorDeFirma.CertificadoSinUsoDeFirma => new(Textos.Error_PalabraCertificadoSinUsoDeFirma, GravedadDeError.Error, Textos.Error_CertificadoSinUsoDeFirma, SalidaDeError.ElegirCertificado),
        ErrorDeFirma.CertificadoVencido => new(Textos.Error_PalabraCertificadoVencido, GravedadDeError.Error, Textos.Error_CertificadoVencido, SalidaDeError.ElegirCertificado),
        ErrorDeFirma.CertificadoAunNoVigente => new(Textos.Error_PalabraCertificadoAunNoVigente, GravedadDeError.Error, Textos.Error_CertificadoAunNoVigente, SalidaDeError.ElegirCertificado),
        ErrorDeFirma.NoAdmiteMasFirmas => new(Textos.Error_PalabraNoAdmiteMasFirmas, GravedadDeError.Error, Textos.Confirmar_ErrorNoAdmiteMasFirmas, SalidaDeError.ElegirPdf),
        ErrorDeFirma.PdfProtegido => new(Textos.Error_PalabraPdfProtegido, GravedadDeError.Aviso, Textos.Confirmar_ErrorPdfProtegido, SalidaDeError.EscribirContrasenaPdf),
        ErrorDeFirma.ContrasenaPdfIncorrecta => new(Textos.Error_PalabraContrasenaIncorrecta, GravedadDeError.Error, Textos.Confirmar_ErrorContrasenaPdf, SalidaDeError.EscribirContrasenaPdf),
        ErrorDeFirma.PdfDanado or ErrorDeFirma.PdfIlegible => new(Textos.Error_PalabraPdfDanado, GravedadDeError.Error, Textos.Confirmar_ErrorPdfDanado, SalidaDeError.ElegirPdf),
        ErrorDeFirma.SinPermisoParaGuardar => new(Textos.Error_PalabraSinPermisoParaGuardar, GravedadDeError.Error, Textos.Confirmar_ErrorSinPermiso, SalidaDeError.ElegirCarpeta),
        ErrorDeFirma.SinEspacio => new(Textos.Error_PalabraSinEspacio, GravedadDeError.Error, Textos.Confirmar_ErrorSinEspacio, SalidaDeError.ElegirCarpeta),
        ErrorDeFirma.ComprobacionFallida => new(Textos.Error_PalabraComprobacionFallida, GravedadDeError.Error, Textos.Confirmar_ErrorComprobacion, SalidaDeError.Reintentar),
        ErrorDeFirma.EncimaDeOtraFirma => new(Textos.Error_PalabraComprobacionFallida, GravedadDeError.Error, Textos.Colocar_AyudaEncima, SalidaDeError.Reintentar),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };

    /// <summary>La misma tabla para los errores que produce el certificado al abrirlo.</summary>
    internal static DescripcionDeError Describir(ErrorDeCertificado error) => error switch
    {
        ErrorDeCertificado.SinUsoDeFirma => Describir(ErrorDeFirma.CertificadoSinUsoDeFirma),
        ErrorDeCertificado.Vencido => Describir(ErrorDeFirma.CertificadoVencido),
        ErrorDeCertificado.AunNoVigente => Describir(ErrorDeFirma.CertificadoAunNoVigente),
        ErrorDeCertificado.ContrasenaIncorrecta => new(Textos.Error_PalabraContrasenaIncorrecta, GravedadDeError.Error, Textos.Contrasena_Incorrecta, SalidaDeError.ElegirCertificado),
        _ => new(Textos.Error_PalabraArchivoNoValido, GravedadDeError.Error, Textos.Error_ArchivoNoValido, SalidaDeError.ElegirCertificado),
    };

    /// <summary>El texto de la salida del error, el que lleva el botón.</summary>
    internal static string TextoDeSalida(SalidaDeError salida) => salida switch
    {
        SalidaDeError.ElegirCertificado => Textos.Confirmar_SalidaElegirCertificado,
        SalidaDeError.ElegirPdf => Textos.Confirmar_SalidaElegirPdf,
        SalidaDeError.EscribirContrasenaPdf => Textos.Confirmar_SalidaEscribirContrasenaPdf,
        SalidaDeError.ElegirCarpeta => Textos.Confirmar_SalidaElegirCarpeta,
        SalidaDeError.IntentarDeNuevo => Textos.Movil_SalidaIntentarDeNuevo,
        _ => Textos.Confirmar_SalidaReintentar,
    };

    private sealed record Intento(ResultadoDeFirma? Firma, ErrorDeCertificado? ErrorDeCertificado, FirmadoGuardado? Guardado = null);

    private async Task<Intento> IntentarAsync(byte[] pkcs12, string contrasena, string rutaPdf, string destino, string? contrasenaPdf, AjustesDeUsuario ajustes, Colocacion? colocacion, byte[]? png)
    {
        var apertura = importar.Ejecutar(pkcs12, contrasena);
        if (apertura.Error is { } errorCert)
        {
            return new Intento(null, errorCert);
        }

        using var certificado = apertura.Certificado!;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Intento(new ResultadoDeFirma(null, default, ErrorDeFirma.SinPermisoParaGuardar), null);
        }

        var resultado = firmar.Ejecutar(new SolicitudDeFirma(rutaPdf, destino, certificado)
        {
            ContrasenaPdf = contrasenaPdf,
            Colocacion = colocacion,
            AparienciaPng = png,
            AnadirSelloDeTiempo = ajustes.AnadirSelloDeTiempo,
            DireccionDelSello = ajustes.DireccionDelSello,
            RecordarColocacion = ajustes.RecordarColocacion,
        });
        if (resultado.Error is not null)
        {
            return new Intento(resultado, null);
        }

        // Comprobado: ahora va a su sitio definitivo (en Android, Archivos › FIRMATH › Firmados).
        var guardadoFinal = await guardado.GuardarAsync(resultado.RutaDelFirmado!).ConfigureAwait(false);
        return guardadoFinal.Error is { } errorAlGuardar
            ? new Intento(resultado with { RutaDelFirmado = null, Error = errorAlGuardar }, null)
            : new Intento(resultado, null, guardadoFinal);
    }

    private ResumenDeFirmado? Aplicar(Intento intento)
    {
        if (intento.ErrorDeCertificado is { } errorCert)
        {
            if (errorCert == ErrorDeCertificado.ContrasenaIncorrecta)
            {
                ErrorDeContrasena = Textos.Contrasena_Incorrecta;
            }
            else
            {
                MostrarError(Describir(errorCert));
            }

            return null;
        }

        var firma = intento.Firma!;
        if (firma.Error is { } error)
        {
            MostrarError(error);
            return null;
        }

        var carpeta = guardado.EnElTelefono ? Textos.Movil_CarpetaEnFirmado : CarpetaAmigable;
        return new ResumenDeFirmado(intento.Guardado!.Ruta!, sesion.Datos!.Titular, reloj.Ahora.ToLocalTime(), carpeta, _pdf.Colocacion?.Pagina)
        {
            Nombre = intento.Guardado.Nombre,
            SinSelloDeTiempo = firma.Sello == EstadoDelSello.Fallido,
        };
    }

    private void MostrarError(ErrorDeFirma error) => MostrarError(Describir(error, guardado.EnElTelefono));

    private void MostrarError(DescripcionDeError descripcion)
    {
        _salida = descripcion.Salida;
        ErrorPalabra = descripcion.Palabra;
        ErrorGravedad = descripcion.Gravedad;
        ErrorFrase = descripcion.Frase;
        ErrorSalida = TextoDeSalida(descripcion.Salida);
    }

    private void LimpiarErrores()
    {
        _salida = SalidaDeError.Ninguna;
        ErrorFrase = null;
        ErrorSalida = string.Empty;
        ErrorDeContrasena = null;
    }

    /// <summary>La salida que ofrece el error mostrado: lleva a donde se puede arreglar.</summary>
    [RelayCommand]
    private async Task SalidaAsync()
    {
        var salida = _salida;
        LimpiarErrores();
        switch (salida)
        {
            case SalidaDeError.ElegirCertificado:
                await navegacion.NavigateTo<ImportarCertificadoViewModel>(new Importar.SwitchCertificate(_pdf)).ConfigureAwait(true);
                break;
            case SalidaDeError.ElegirPdf:
                await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
                break;
            case SalidaDeError.EscribirContrasenaPdf:
                PideContrasenaPdf = true;
                break;
            case SalidaDeError.ElegirCarpeta:
                if (await selector.ElegirCarpetaAsync().ConfigureAwait(true) is { } carpeta)
                {
                    CambiarCarpeta(carpeta);
                }

                break;
            default:
                break;
        }
    }

    /// <summary>"Volver a escribirla": limpia la contraseña del certificado y pide el foco para el campo.</summary>
    [RelayCommand]
    private void VolverAEscribirContrasena()
    {
        Contrasena = string.Empty;
        ErrorDeContrasena = null;
        EnfocarContrasena = true;
    }

    /// <summary>
    /// "Elegir otro" en la tarjeta del certificado: con varios recordados, los muestra para elegir uno;
    /// si no, lleva a importar otro.
    /// </summary>
    [RelayCommand]
    private Task ElegirOtroCertificadoAsync() => gestion.Listar().Count > 1
        ? navegacion.NavigateTo<CertificadosViewModel>(_pdf)
        : navegacion.NavigateTo<ImportarCertificadoViewModel>(new Importar.SwitchCertificate(_pdf));

    /// <summary>"Cambiar": de vuelta a Colocar, que conserva el recuadro o la firma invisible.</summary>
    [RelayCommand]
    private Task CambiarColocacionAsync() => navegacion.VolverAsync();

    [RelayCommand]
    private Task AtrasAsync() => navegacion.VolverAsync();

    /// <summary>"Cancelar", en la franja de pasos de Windows: deja la firma y vuelve a la Mesa.</summary>
    [RelayCommand]
    private Task CancelarAsync() => navegacion.VolverALaMesaAsync();
}
