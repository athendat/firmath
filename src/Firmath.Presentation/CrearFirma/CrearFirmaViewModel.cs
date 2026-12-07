// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Firma;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.CrearFirma;

/// <summary>Cómo se crea la firma.</summary>
public enum PestanaDeFirma { Dibujar, Escribir, Imagen }

/// <summary>
/// Crear mi firma: dibujar, escribir o elegir una imagen, con la vista previa y los datos que la acompañan.
/// La primera vez es el paso "2 de 2" de la configuración inicial y al guardar lleva a la Mesa; al volver
/// desde Ajustes ("Editar mi firma") carga la apariencia guardada y al guardar vuelve a donde estaba.
/// El PNG de la vista previa y el final los genera la plataforma con <see cref="IAppearanceRenderer"/>.
/// </summary>
public sealed partial class CrearFirmaViewModel(
    CrearApariencia crear,
    CertificadoEnSesion sesion,
    IClock reloj,
    IAppearanceRenderer renderizador,
    ISelectorDeImagenes selector,
    INavigationService navegacion,
    ITextosDeCrearFirma textos,
    Inicio.AbrirParaFirmar abrirParaFirmar,
    ImageCropRequest cropRequest,
    ICamera? camera = null) : ObservableObject, INavegable
{
    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly List<List<PuntoDeTrazo>> _trazos = [];
    private byte[]? _imagen;
    private byte[]? _logo;
    private int _version;
    private bool _cargando;
    private Inicio.PdfTrasLaPrimeraVez? _pdfTrasLaPrimeraVez;

    public string Etapa { get; } = Textos.CrearFirma_Etapa;

    public string Titulo { get; } = Textos.CrearFirma_Titulo;

    public string Indicacion { get; } = Textos.CrearFirma_Indicacion;

    public string TuTrazo { get; } = Textos.CrearFirma_TuTrazo;

    public string PestanasAccesible { get; } = Textos.CrearFirma_Pestanas;

    public string DibujarTexto { get; } = Textos.CrearFirma_Dibujar;

    public string EscribirTexto { get; } = Textos.CrearFirma_Escribir;

    public string ImagenTexto { get; } = Textos.CrearFirma_Imagen;

    public string LienzoAccesible { get; } = textos.LienzoAccesible;

    public string LienzoVacio { get; } = textos.LienzoVacio;

    public string LienzoAyuda { get; } = textos.LienzoAyuda;

    public string BorrarTexto { get; } = Textos.CrearFirma_Borrar;

    public string NombreEtiqueta { get; } = Textos.CrearFirma_NombreEtiqueta;

    public string EstiloDeLetraAccesible { get; } = Textos.CrearFirma_EstiloDeLetra;

    public string ImagenZona { get; } = textos.ImagenZona;

    public string ImagenFormatos { get; } = textos.ImagenFormatos;

    public string ImagenAviso { get; } = Textos.CrearFirma_ImagenAviso;

    public string VistaPreviaTitulo { get; } = Textos.CrearFirma_VistaPrevia;

    public string AcompanaTitulo { get; } = Textos.CrearFirma_Acompana;

    public string OpcionNombreTexto { get; } = Textos.CrearFirma_OpcionNombre;

    public string OpcionFechaTexto { get; } = Textos.CrearFirma_OpcionFecha;

    public string OpcionMotivoTexto { get; } = Textos.CrearFirma_OpcionMotivo;

    public string OpcionLugarTexto { get; } = Textos.CrearFirma_OpcionLugar;

    public string OpcionLogoTexto { get; } = Textos.CrearFirma_OpcionLogo;

    public string AyudaFecha { get; } = Textos.CrearFirma_AyudaFecha;

    public string AyudaMotivo { get; } = Textos.CrearFirma_AyudaMotivo;

    public string AyudaLugar { get; } = Textos.CrearFirma_AyudaLugar;

    public string AyudaLogo { get; } = Textos.CrearFirma_AyudaLogo;

    /// <summary>Lo que se ve a la derecha de Logo: "Imagen PNG" o el nombre del archivo elegido.</summary>
    public string AyudaDelLogo => NombreDelLogo ?? AyudaLogo;

    public string AtrasTexto { get; } = Textos.CrearFirma_Atras;

    public string GuardarTexto { get; } = Textos.CrearFirma_Guardar;

    /// <summary>Los tres estilos de letra, con su nombre tal como se ve en el diseño.</summary>
    public string NombreCaveat { get; } = "Caveat";

    public string NombreNothingYouCouldDo { get; } = "Nothing You Could Do";

    public string NombreReenieBeanie { get; } = "Reenie Beanie";

    /// <summary>Ancho del lienzo donde se dibuja, en las unidades que usa la vista (el XAML usa el mismo).</summary>
    public const double AnchoDelLienzo = 480;

    /// <summary>Alto del lienzo (240, como en el diseño).</summary>
    public const double AltoDelLienzo = 240;

    /// <summary>Los trazos dibujados hasta ahora, para que la vista los pinte.</summary>
    public IReadOnlyList<IReadOnlyList<PuntoDeTrazo>> Trazos => _trazos;

    /// <summary>La primera vez; con una firma ya guardada (Editar mi firma) es falso.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MuestraEtapa))]
    private bool _esEdicion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsDibujar), nameof(EsEscribir), nameof(EsImagen), nameof(PuedeGuardar))]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
    private PestanaDeFirma _pestana = PestanaDeFirma.Dibujar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeGuardar))]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand))]
    private string _nombre = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsCaveat), nameof(EsNothingYouCouldDo), nameof(EsReenieBeanie))]
    private EstiloDeLetra _estilo = EstiloDeLetra.Caveat;

    [ObservableProperty]
    private string? _nombreDeLaImagen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AyudaDelLogo))]
    private string? _nombreDelLogo;

    [ObservableProperty]
    private bool _opcionNombre = OpcionesDeApariencia.PorDefecto.Nombre;

    [ObservableProperty]
    private bool _opcionFecha = OpcionesDeApariencia.PorDefecto.FechaYHora;

    [ObservableProperty]
    private bool _opcionMotivo = OpcionesDeApariencia.PorDefecto.Motivo;

    [ObservableProperty]
    private bool _opcionLugar = OpcionesDeApariencia.PorDefecto.Lugar;

    [ObservableProperty]
    private bool _opcionLogo = OpcionesDeApariencia.PorDefecto.Logo;

    [ObservableProperty]
    private string _motivo = string.Empty;

    [ObservableProperty]
    private string _lugar = string.Empty;

    /// <summary>El PNG de la vista previa, o null mientras no haya nada que mostrar ("Tu trazo").</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayVistaPrevia), nameof(MuestraVistaPreviaVacia))]
    private byte[]? _vistaPrevia;

    /// <summary>El error de la pantalla (imagen ilegible, no se pudo guardar...), con su frase.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string? _error;

    public bool MuestraEtapa => !EsEdicion;

    public bool EsDibujar
    {
        get => Pestana == PestanaDeFirma.Dibujar;
        set => ElegirPestana(value, PestanaDeFirma.Dibujar);
    }

    public bool EsEscribir
    {
        get => Pestana == PestanaDeFirma.Escribir;
        set => ElegirPestana(value, PestanaDeFirma.Escribir);
    }

    public bool EsImagen
    {
        get => Pestana == PestanaDeFirma.Imagen;
        set => ElegirPestana(value, PestanaDeFirma.Imagen);
    }

    public bool EsCaveat
    {
        get => Estilo == EstiloDeLetra.Caveat;
        set => ElegirEstilo(value, EstiloDeLetra.Caveat);
    }

    public bool EsNothingYouCouldDo
    {
        get => Estilo == EstiloDeLetra.NothingYouCouldDo;
        set => ElegirEstilo(value, EstiloDeLetra.NothingYouCouldDo);
    }

    public bool EsReenieBeanie
    {
        get => Estilo == EstiloDeLetra.ReenieBeanie;
        set => ElegirEstilo(value, EstiloDeLetra.ReenieBeanie);
    }

    public bool HayTrazo => _trazos.Any(t => t.Count > 0);

    public bool HayError => !string.IsNullOrEmpty(Error);

    public bool HayVistaPrevia => VistaPrevia is not null;

    public bool MuestraVistaPreviaVacia => VistaPrevia is null;

    /// <summary>El nombre del titular, para la ayuda de la opción Nombre.</summary>
    public string AyudaNombre => sesion.Datos?.Titular ?? string.Empty;

    /// <summary>Guardar se activa con algo que guardar en la pestaña visible.</summary>
    public bool PuedeGuardar => Pestana switch
    {
        PestanaDeFirma.Dibujar => HayTrazo,
        PestanaDeFirma.Escribir => !string.IsNullOrWhiteSpace(Nombre),
        _ => _imagen is not null,
    };

    /// <summary>Las líneas de datos que acompañan a la firma, según las opciones marcadas.</summary>
    public IReadOnlyList<string> Lineas => LineasDeApariencia.Componer(
        OpcionNombre, sesion.Datos?.Titular, OpcionFecha, reloj.Ahora, OpcionMotivo, Motivo, OpcionLugar, Lugar);

    /// <summary>La última actualización de la vista previa; las pruebas la esperan.</summary>
    internal Task VistaPreviaPendiente { get; private set; } = Task.CompletedTask;

    /// <summary>La elección del logo en curso; las pruebas la esperan.</summary>
    internal Task LogoPendiente { get; private set; } = Task.CompletedTask;

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        _pdfTrasLaPrimeraVez = parametro as Inicio.PdfTrasLaPrimeraVez;
        _cargando = true;
        try
        {
            Nombre = sesion.Datos?.Titular ?? string.Empty;
            if (crear.Actual() is { } guardada)
            {
                Cargar(guardada);
            }
        }
        finally
        {
            _cargando = false;
        }

        OnPropertyChanged(nameof(AyudaNombre));
        OnPropertyChanged(nameof(HayTrazo));
        OnPropertyChanged(nameof(Trazos));
        GuardarCommand.NotifyCanExecuteChanged();
        if (parametro is RecoveredPhoto photo)
        {
            // La foto que llegó tras reiniciar Android la app (#104): se abre en la pestaña Imagen.
            Pestana = PestanaDeFirma.Imagen;
            return AbrirImagenAsync(photo.Path);
        }

        return ActualizarVistaPrevia();
    }

    private void Cargar(Apariencia guardada)
    {
        EsEdicion = true;
        Pestana = guardada.Tipo switch
        {
            TipoDeApariencia.Texto => PestanaDeFirma.Escribir,
            TipoDeApariencia.Imagen => PestanaDeFirma.Imagen,
            _ => PestanaDeFirma.Dibujar,
        };
        _trazos.Clear();
        _trazos.AddRange(guardada.Trazos.Select(t => t.ToList()));
        if (guardada.Texto.Length > 0)
        {
            Nombre = guardada.Texto;
        }

        Estilo = guardada.Estilo;
        _imagen = guardada.Imagen;
        NombreDeLaImagen = guardada.Imagen is null ? null : string.Empty;
        _logo = guardada.Logo;
        var o = guardada.Opciones;
        (OpcionNombre, OpcionFecha, OpcionLugar, OpcionMotivo, OpcionLogo) = (o.Nombre, o.FechaYHora, o.Lugar, o.Motivo, o.Logo);
        (Lugar, Motivo) = (o.LugarTexto, o.MotivoTexto);
    }

    // ----- Dibujar -----

    /// <summary>Empieza un trazo nuevo en ese punto del lienzo.</summary>
    public void IniciarTrazo(double x, double y)
    {
        _trazos.Add([new PuntoDeTrazo(x, y)]);
        TrazoCambio();
    }

    /// <summary>Añade un punto al trazo en curso.</summary>
    public void AgregarPunto(double x, double y)
    {
        if (_trazos.Count > 0)
        {
            _trazos[^1].Add(new PuntoDeTrazo(x, y));
        }
    }

    /// <summary>Se levantó el puntero: el trazo está completo y la vista previa se actualiza.</summary>
    public Task TerminarTrazoAsync()
    {
        TrazoCambio();
        return ActualizarVistaPrevia();
    }

    [RelayCommand]
    private Task BorrarAsync()
    {
        _trazos.Clear();
        OnPropertyChanged(nameof(Trazos));
        TrazoCambio();
        return ActualizarVistaPrevia();
    }

    private void TrazoCambio()
    {
        OnPropertyChanged(nameof(HayTrazo));
        OnPropertyChanged(nameof(PuedeGuardar));
        GuardarCommand.NotifyCanExecuteChanged();
    }

    // ----- Imagen -----

    [RelayCommand]
    private async Task ElegirImagenAsync()
    {
        if (await selector.ElegirImagenAsync().ConfigureAwait(true) is { } ruta
            && await cropRequest.RequestAsync(ruta).ConfigureAwait(true) is { } recorte)
        {
            // En Android pasa antes por Recortar (#105); en Windows llega tal cual.
            await AbrirImagenAsync(recorte).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// «Fotografiar mi firma» (Android): la foto pasa a ser la imagen de la firma. Si la cámara falla, el error se ve
    /// en la pantalla en lugar de cerrar la app (#104).
    /// </summary>
    [RelayCommand]
    private async Task TakePhotoAsync()
    {
        if (camera is null)
        {
            return;
        }

        string? photo;
        try
        {
            photo = await camera.TakePhotoAsync().ConfigureAwait(true);
        }
        catch (Exception)
        {
            Error = Textos.CreateSignature_CameraError;
            return;
        }

        if (photo is not null && await cropRequest.RequestAsync(photo).ConfigureAwait(true) is { } cropped)
        {
            await AbrirImagenAsync(cropped).ConfigureAwait(true);
        }
    }

    /// <summary>Toma la foto o el escaneo elegido o soltado en la zona.</summary>
    public async Task AbrirImagenAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        Error = null;
        var bytes = await LeerImagenAsync(ruta, jpgPermitido: true).ConfigureAwait(true);
        if (bytes is null)
        {
            Error = Textos.CrearFirma_ErrorImagen;
            return;
        }

        _imagen = bytes;
        NombreDeLaImagen = Path.GetFileName(ruta);
        OnPropertyChanged(nameof(PuedeGuardar));
        GuardarCommand.NotifyCanExecuteChanged();
        await ActualizarVistaPrevia().ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ElegirLogoAsync()
    {
        if (await selector.ElegirImagenAsync().ConfigureAwait(true) is { } ruta)
        {
            await AbrirLogoAsync(ruta).ConfigureAwait(true);
        }
        else if (_logo is null)
        {
            OpcionLogo = false;
        }
    }

    /// <summary>Toma el logo elegido; tiene que ser un PNG.</summary>
    public async Task AbrirLogoAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        Error = null;
        var bytes = await LeerImagenAsync(ruta, jpgPermitido: false).ConfigureAwait(true);
        if (bytes is null)
        {
            Error = Textos.CrearFirma_ErrorLogo;
            if (_logo is null)
            {
                OpcionLogo = false;
            }

            return;
        }

        _logo = bytes;
        NombreDelLogo = Path.GetFileName(ruta);
        OpcionLogo = true;
        await ActualizarVistaPrevia().ConfigureAwait(true);
    }

    private static async Task<byte[]?> LeerImagenAsync(string ruta, bool jpgPermitido)
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(ruta).ConfigureAwait(true);
            var esPng = bytes.AsSpan().StartsWith(FirmaPng);
            var esJpg = bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]);
            return esPng || (jpgPermitido && esJpg) ? bytes : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // ----- Guardar -----

    [RelayCommand(CanExecute = nameof(PuedeGuardar))]
    private async Task GuardarAsync()
    {
        Error = null;
        var solicitud = Solicitud();
        if (solicitud is null)
        {
            return;
        }

        byte[] png;
        try
        {
            // Se genera de nuevo para que la hora sea la del momento de guardar.
            png = await renderizador.GenerarPngAsync(solicitud).ConfigureAwait(true);
        }
#pragma warning disable CA1031 // El motor de dibujo de cada plataforma puede fallar de muchas formas; todas se explican en pantalla.
        catch (Exception)
#pragma warning restore CA1031
        {
            Error = Textos.CrearFirma_ErrorGenerar;
            return;
        }

        var apariencia = new Apariencia(
            solicitud.Tipo, solicitud.Trazos, solicitud.AnchoDelLienzo, solicitud.AltoDelLienzo, solicitud.Texto,
            solicitud.Estilo, solicitud.Imagen, Opciones(), solicitud.Logo, png);
        try
        {
            if (crear.Ejecutar(apariencia) is { } error)
            {
                Error = error switch
                {
                    ErrorDeApariencia.ImagenNoValida => Textos.CrearFirma_ErrorImagen,
                    ErrorDeApariencia.LogoNoValido => Textos.CrearFirma_ErrorLogo,
                    ErrorDeApariencia.SinPng => Textos.CrearFirma_ErrorGenerar,
                    _ => Textos.CrearFirma_ErrorGuardar,
                };
                return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = Textos.CrearFirma_ErrorGuardar;
            return;
        }

        // La primera vez, el flujo termina en la Mesa (o sigue con el PDF que espera); al editar, se vuelve a donde se estaba.
        if (EsEdicion)
        {
            await navegacion.VolverAsync().ConfigureAwait(true);
        }
        else if (_pdfTrasLaPrimeraVez is { } pdf)
        {
            await abrirParaFirmar.AbrirAsync(pdf.Ruta).ConfigureAwait(true);
        }
        else
        {
            await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private Task AtrasAsync() => navegacion.VolverAsync();

    // ----- Piezas -----

    private OpcionesDeApariencia Opciones() => new(
        OpcionNombre, OpcionFecha, OpcionLugar, OpcionMotivo, OpcionLogo && _logo is not null,
        Lugar.Trim(), Motivo.Trim());

    private SolicitudDeApariencia? Solicitud()
    {
        if (!PuedeGuardar)
        {
            return null;
        }

        var tipo = Pestana switch
        {
            PestanaDeFirma.Escribir => TipoDeApariencia.Texto,
            PestanaDeFirma.Imagen => TipoDeApariencia.Imagen,
            _ => TipoDeApariencia.Trazo,
        };
        return new SolicitudDeApariencia(
            tipo,
            tipo == TipoDeApariencia.Trazo ? _trazos.Select(t => (IReadOnlyList<PuntoDeTrazo>)t.ToArray()).ToArray() : [],
            AnchoDelLienzo,
            AltoDelLienzo,
            tipo == TipoDeApariencia.Texto ? Nombre.Trim() : string.Empty,
            Estilo,
            tipo == TipoDeApariencia.Imagen ? _imagen : null,
            OpcionLogo ? _logo : null,
            Lineas);
    }

    private void ElegirPestana(bool marcada, PestanaDeFirma pestana)
    {
        if (marcada)
        {
            Pestana = pestana;
        }
    }

    private void ElegirEstilo(bool marcado, EstiloDeLetra estilo)
    {
        if (marcado)
        {
            Estilo = estilo;
        }
    }

    private Task ActualizarVistaPrevia() => VistaPreviaPendiente = ActualizarVistaPreviaAsync();

    private async Task ActualizarVistaPreviaAsync()
    {
        var version = ++_version;
        OnPropertyChanged(nameof(Lineas));
        var solicitud = Solicitud();
        if (solicitud is null)
        {
            VistaPrevia = null;
            return;
        }

        try
        {
            var png = await renderizador.GenerarPngAsync(solicitud).ConfigureAwait(true);
            if (version == _version)
            {
                VistaPrevia = png;
            }
        }
#pragma warning disable CA1031 // Ver GuardarAsync: cualquier fallo del motor de dibujo se explica en pantalla.
        catch (Exception)
#pragma warning restore CA1031
        {
            if (version == _version)
            {
                VistaPrevia = null;
                Error = Textos.CrearFirma_ErrorGenerar;
            }
        }
    }

    // Cualquier cambio en lo que se ve actualiza la vista previa (salvo durante la carga inicial).
    partial void OnPestanaChanged(PestanaDeFirma value) => Refrescar();

    partial void OnNombreChanged(string value) => Refrescar();

    partial void OnEstiloChanged(EstiloDeLetra value) => Refrescar();

    partial void OnOpcionNombreChanged(bool value) => Refrescar();

    partial void OnOpcionFechaChanged(bool value) => Refrescar();

    partial void OnOpcionMotivoChanged(bool value) => Refrescar();

    partial void OnOpcionLugarChanged(bool value) => Refrescar();

    partial void OnMotivoChanged(string value) => Refrescar();

    partial void OnLugarChanged(string value) => Refrescar();

    partial void OnOpcionLogoChanged(bool value)
    {
        if (_cargando)
        {
            return;
        }

        if (value && _logo is null)
        {
            // Marcar Logo pide la imagen; si se cancela, la casilla vuelve a quedar sin marcar.
            LogoPendiente = ElegirLogoCommand.ExecuteAsync(null);
        }
        else
        {
            Refrescar();
        }
    }

    private void Refrescar()
    {
        if (!_cargando)
        {
            _ = ActualizarVistaPrevia();
        }
    }
}
