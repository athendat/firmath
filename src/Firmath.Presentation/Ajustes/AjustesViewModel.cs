// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Legal;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Temas;

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Ajustes: cada cambio se guarda al instante y se aplica al momento. Si no se puede guardar, el error
/// aparece en la propia pantalla y el valor vuelve al guardado.
/// </summary>
public sealed partial class AjustesViewModel : ObservableObject
{
    private readonly ISettingsStore _almacen;
    private readonly IFilePicker _selector;
    private readonly IThemeService _temas;
    private readonly INavigationService _navegacion;
    private readonly ITextosDeAjustes _textos;
    private readonly IAbridorDeEnlaces _enlaces;
    private readonly string _version;
    private AjustesDeUsuario _ajustes;

    /// <summary>Carga los ajustes guardados, o los predeterminados, al crear la pantalla.</summary>
    public AjustesViewModel(
        ISettingsStore almacen,
        IRutasDeUsuario rutas,
        IFilePicker selector,
        IThemeService temas,
        INavigationService navegacion,
        ITextosDeAjustes textos,
        IVersionDelProducto producto,
        IAbridorDeEnlaces enlaces)
    {
        _almacen = almacen;
        _selector = selector;
        _temas = temas;
        _navegacion = navegacion;
        _textos = textos;
        _enlaces = enlaces;
        _version = producto.Version;
        _ajustes = almacen.Cargar(rutas.CarpetaDeFirmados);
    }

    public string Titulo { get; } = Textos.Ajustes_Titulo;

    public string VolverTexto { get; } = Textos.Ajustes_Volver;

    public string CarpetaEtiqueta => _textos.CarpetaEtiqueta;

    public string CambiarTexto { get; } = Textos.Ajustes_Cambiar;

    public string SufijoEtiqueta { get; } = Textos.Ajustes_SufijoEtiqueta;

    public string TemaEtiqueta { get; } = Textos.Ajustes_TemaEtiqueta;

    public string TemaAyuda => _textos.TemaAyuda;

    public string ClaroTexto { get; } = Textos.Ajustes_Claro;

    public string OscuroTexto { get; } = Textos.Ajustes_Oscuro;

    public string ComoWindowsTexto { get; } = Textos.Ajustes_ComoWindows;

    /// <summary>Texto del tercer tema en la app Android (MAUI). Solo lo usa Android, hasta la etapa 2 del rediseño.</summary>
    public string TemaDelSistemaAndroidTexto { get; } = Textos.Ajustes_TemaDelSistemaAndroid;

    public string RecordarEtiqueta { get; } = Textos.Ajustes_RecordarEtiqueta;

    public string RecordarAyuda { get; } = Textos.Ajustes_RecordarAyuda;

    public string ComprobarEtiqueta { get; } = Textos.Ajustes_ComprobarEtiqueta;

    public string ComprobarAyuda => _textos.ComprobarAyuda;

    public string SelloEtiqueta { get; } = Textos.Ajustes_SelloEtiqueta;

    public string SelloAyuda => _textos.SelloAyuda;

    public string DireccionEtiqueta { get; } = Textos.Ajustes_DireccionEtiqueta;

    public string ActivadoTexto { get; } = Textos.Ajustes_Activado;

    public string DesactivadoTexto { get; } = Textos.Ajustes_Desactivado;

    public string EditarFirmaTexto { get; } = Textos.Ajustes_EditarFirma;

    public string AcercaDeEtiqueta { get; } = Textos.Ajustes_AcercaDe;

    /// <summary>«FIRMATH es software libre…»: la licencia y que el código es público (AGPL-3.0, sección 13).</summary>
    public string LicenciaTexto { get; } = Textos.Ajustes_Licencia;

    public string CodigoFuenteTexto { get; } = Textos.Ajustes_CodigoFuente;

    public string VerLicenciaTexto { get; } = Textos.Ajustes_VerLicencia;

    public string ComponentesTexto { get; } = Textos.Ajustes_Componentes;

    public string TextosLegalesTexto { get; } = Textos.Ajustes_TextosLegales;

    /// <summary>«FIRMATH», al pie de Ajustes, antes de la versión.</summary>
    public string PieMarca { get; } = Textos.Ajustes_PieMarca;

    /// <summary>«0.2.0 desarrollada por», con la versión que da la plataforma; le siguen el isotipo y el enlace a Athendat.</summary>
    public string PieVersion => Formato.Aplicar(Textos.Ajustes_PieVersion, _version);

    /// <summary>«Athendat», el enlace a athendat.cu (los textos de la Bienvenida).</summary>
    public string PieAthendat { get; } = Textos.Bienvenida_PieAthendat;

    public string PieAthendatAyuda { get; } = Textos.Bienvenida_PieAthendatAyuda;

    public Uri PieAthendatSitio { get; } = new(Textos.Bienvenida_PieAthendatSitio);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string? _errorPalabra;

    [ObservableProperty]
    private string? _errorFrase;

    [ObservableProperty]
    private string? _errorSalida;

    /// <summary>La carpeta de los firmados, tal como se guarda.</summary>
    public string Carpeta => _ajustes.CarpetaDeFirmados;

    /// <summary>Lo que se ve en la fila de la carpeta: en el teléfono, «Archivos › FIRMATH › Firmados»; en Windows, la carpeta guardada.</summary>
    public string CarpetaMostrada => _textos.CarpetaFija ?? Carpeta;

    /// <summary>Si la fila de la carpeta tiene el botón «Cambiar».</summary>
    public bool PuedeCambiarCarpeta => _textos.PuedeCambiarCarpeta;

    /// <summary>El sufijo que se añade al nombre del original. Sin caracteres que no valen en un nombre de archivo.</summary>
    public string Sufijo
    {
        get => _ajustes.SufijoDelFirmado;
        set
        {
            var invalidos = NombresDeArchivo.Invalidos;
            var limpio = new string(value.Where(c => Array.IndexOf(invalidos, c) < 0).ToArray());
            Cambiar(a => a with { SufijoDelFirmado = limpio }, nameof(Sufijo), nameof(Ejemplo));
        }
    }

    /// <summary>El ejemplo de "Añadir al nombre del archivo".</summary>
    public string Ejemplo => Formato.Aplicar(Textos.Ajustes_Ejemplo, Sufijo);

    public Tema TemaElegido => _ajustes.Tema;

    /// <summary>Para los botones del selector de tema (la vista enlaza un bool por opción).</summary>
    public bool EsClaro => _ajustes.Tema == Tema.Claro;

    public bool EsOscuro => _ajustes.Tema == Tema.Oscuro;

    public bool EsDelSistema => _ajustes.Tema == Tema.DelSistema;

    public bool RecordarColocacion
    {
        get => _ajustes.RecordarColocacion;
        set => Cambiar(a => a with { RecordarColocacion = value }, nameof(RecordarColocacion));
    }

    public bool ComprobarEnLinea
    {
        get => _ajustes.ComprobarEnLinea;
        set => Cambiar(a => a with { ComprobarEnLinea = value }, nameof(ComprobarEnLinea));
    }

    public bool AnadirSelloDeTiempo
    {
        get => _ajustes.AnadirSelloDeTiempo;
        set => Cambiar(a => a with { AnadirSelloDeTiempo = value }, nameof(AnadirSelloDeTiempo));
    }

    public string DireccionDelSello
    {
        get => _ajustes.DireccionDelSello;
        set => Cambiar(a => a with { DireccionDelSello = value.Trim() }, nameof(DireccionDelSello));
    }

    public bool HayError => !string.IsNullOrEmpty(ErrorPalabra);

    [RelayCommand]
    private void ElegirClaro() => ElegirTema(Tema.Claro);

    [RelayCommand]
    private void ElegirOscuro() => ElegirTema(Tema.Oscuro);

    [RelayCommand]
    private void ElegirDelSistema() => ElegirTema(Tema.DelSistema);

    [RelayCommand]
    private async Task ElegirCarpetaAsync()
    {
        if (await _selector.ElegirCarpetaAsync().ConfigureAwait(true) is { } carpeta)
        {
            Cambiar(a => a with { CarpetaDeFirmados = carpeta }, nameof(Carpeta));
        }
    }

    /// <summary>"Editar mi firma": abre Crear mi firma con la apariencia guardada; al guardar vuelve a Ajustes.</summary>
    [RelayCommand]
    private Task EditarFirmaAsync() => _navegacion.NavigateTo<CrearFirma.CrearFirmaViewModel>();

    [RelayCommand]
    private Task VolverALaMesaAsync() => _navegacion.VolverALaMesaAsync();

    [RelayCommand]
    private Task VerCodigoFuenteAsync() => _enlaces.AbrirAsync(TextosLegales.CodigoFuente);

    [RelayCommand]
    private Task VerLicenciaAsync() => _enlaces.AbrirAsync(TextosLegales.Licencia);

    [RelayCommand]
    private Task VerComponentesAsync() => _enlaces.AbrirAsync(TextosLegales.ComponentesDeTerceros);

    [RelayCommand]
    private Task VerTextosLegalesAsync() => _enlaces.AbrirAsync(TextosLegales.Terminos);

    [RelayCommand]
    private Task AbrirAthendatAsync() => _enlaces.AbrirAsync(PieAthendatSitio);

    private void ElegirTema(Tema tema)
    {
        if (Cambiar(a => a with { Tema = tema }, nameof(TemaElegido), nameof(EsClaro), nameof(EsOscuro), nameof(EsDelSistema)))
        {
            _temas.Aplicar(tema);
        }
    }

    /// <summary>Guarda el cambio. Devuelve false si no se pudo, y en ese caso muestra el error y revierte la pantalla.</summary>
    private bool Cambiar(Func<AjustesDeUsuario, AjustesDeUsuario> cambio, params string[] propiedades)
    {
        var nuevos = cambio(_ajustes);
        try
        {
            _almacen.Guardar(nuevos);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorPalabra = Textos.Error_PalabraSinPermisoParaGuardar;
            ErrorFrase = Textos.Confirmar_ErrorSinPermiso;
            ErrorSalida = Textos.Confirmar_SalidaElegirCarpeta;
            // Vuelve a mostrar lo guardado, sin el valor que no llegó a guardarse.
            OnPropertyChanged(string.Empty);
            return false;
        }

        _ajustes = nuevos;
        ErrorPalabra = null;
        ErrorFrase = null;
        ErrorSalida = null;
        foreach (var propiedad in propiedades)
        {
            OnPropertyChanged(propiedad);
        }

        return true;
    }
}
