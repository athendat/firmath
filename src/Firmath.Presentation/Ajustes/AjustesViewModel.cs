// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Legal;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Ajustes: cada cambio se guarda al instante y se aplica al momento. Si no se puede guardar, el error
/// aparece en la propia pantalla y el valor vuelve al guardado.
/// </summary>
public sealed partial class AjustesViewModel : ObservableObject
{
    private readonly ISettingsStore _almacen;
    private readonly IFilePicker _selector;
    private readonly INavigationService _navegacion;
    private readonly ITextosDeAjustes _textos;
    private readonly IAbridorDeEnlaces _enlaces;
    private readonly IServicioDeTema _tema;
    private readonly string _version;
    private AjustesDeUsuario _ajustes;
    // Falso si el archivo no se pudo leer: entonces _ajustes son predeterminados y no se guarda nada.
    private readonly bool _ajustesLegibles;

    /// <summary>Carga los ajustes guardados, o los predeterminados, al crear la pantalla.</summary>
    public AjustesViewModel(
        ISettingsStore almacen,
        IRutasDeUsuario rutas,
        IFilePicker selector,
        INavigationService navegacion,
        ITextosDeAjustes textos,
        IVersionDelProducto producto,
        IAbridorDeEnlaces enlaces,
        IServicioDeTema tema)
    {
        _almacen = almacen;
        _selector = selector;
        _navegacion = navegacion;
        _textos = textos;
        _enlaces = enlaces;
        _tema = tema;
        _version = producto.Version;
        _ajustesLegibles = almacen.TryCargarAjustes(rutas.CarpetaDeFirmados, out _ajustes);
    }

    public string Titulo { get; } = Textos.Ajustes_Titulo;

    public string VolverTexto { get; } = Textos.Ajustes_Volver;

    public string CarpetaEtiqueta => _textos.CarpetaEtiqueta;

    public string CambiarTexto { get; } = Textos.Ajustes_Cambiar;

    public string SufijoEtiqueta { get; } = Textos.Ajustes_SufijoEtiqueta;

    public string TemaEtiqueta { get; } = Textos.Ajustes_TemaEtiqueta;

    public string TemaAyuda { get; } = Textos.Ajustes_TemaAyuda;

    public string ClaroTexto { get; } = Textos.Ajustes_TemaClaro;

    public string OscuroTexto { get; } = Textos.Ajustes_TemaOscuro;

    public string SistemaTexto { get; } = Textos.Ajustes_TemaSistema;

    public string RecordarEtiqueta { get; } = Textos.Ajustes_RecordarEtiqueta;

    public string RecordarAyuda { get; } = Textos.Ajustes_RecordarAyuda;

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

    /// <summary>
    /// El tema elegido (Claro, Oscuro o Sistema). Al cambiarlo se guarda y se aplica a toda la ventana, una sola vez. Si no se
    /// puede guardar, no se aplica: queda el tema guardado.
    /// </summary>
    public Tema Tema
    {
        get => _ajustes.Tema;
        set
        {
            // Volver a elegir el tema guardado no es un cambio: no se guarda ni se aplica otra vez, ni se borra un error.
            if (value == _ajustes.Tema)
            {
                return;
            }

            if (Cambiar(a => a with { Tema = value }, nameof(Tema), nameof(EsClaro), nameof(EsOscuro), nameof(EsSistema)))
            {
                _tema.Aplicar(value);
            }
        }
    }

    /// <summary>La opción «Claro» del selector de tema (Papel).</summary>
    public bool EsClaro
    {
        get => Tema == Tema.Claro;
        set
        {
            if (value)
            {
                Tema = Tema.Claro;
            }
        }
    }

    /// <summary>La opción «Oscuro» del selector de tema (Papel nocturno).</summary>
    public bool EsOscuro
    {
        get => Tema == Tema.Oscuro;
        set
        {
            if (value)
            {
                Tema = Tema.Oscuro;
            }
        }
    }

    /// <summary>La opción «Sistema» del selector de tema: sigue al esquema claro u oscuro del sistema.</summary>
    public bool EsSistema
    {
        get => Tema == Tema.Sistema;
        set
        {
            if (value)
            {
                Tema = Tema.Sistema;
            }
        }
    }

    public bool RecordarColocacion
    {
        get => _ajustes.RecordarColocacion;
        set => Cambiar(a => a with { RecordarColocacion = value }, nameof(RecordarColocacion));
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

    /// <summary>Muestra «Sin permiso para guardar» y vuelve a pintar lo guardado.</summary>
    private void MostrarErrorDeGuardado()
    {
        ErrorPalabra = Textos.Error_PalabraSinPermisoParaGuardar;
        ErrorFrase = Textos.Confirmar_ErrorSinPermiso;
        ErrorSalida = Textos.Confirmar_SalidaElegirCarpeta;
        // Vuelve a mostrar lo guardado, sin el valor que no llegó a guardarse.
        OnPropertyChanged(string.Empty);
    }

    /// <summary>
    /// Guarda el cambio. Devuelve false si no se pudo, y en ese caso muestra el error y revierte la pantalla. Tampoco guarda
    /// si el archivo de ajustes no se pudo leer al abrir la pantalla, para no pisar los ajustes reales.
    /// </summary>
    private bool Cambiar(Func<AjustesDeUsuario, AjustesDeUsuario> cambio, params string[] propiedades)
    {
        var nuevos = cambio(_ajustes);
        if (!_ajustesLegibles)
        {
            // Sin leer el archivo no sabemos qué hay guardado: no se escribe nada, para no pisar los ajustes reales.
            MostrarErrorDeGuardado();
            return false;
        }

        try
        {
            _almacen.Guardar(nuevos);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MostrarErrorDeGuardado();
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
