// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Verificar;

/// <summary>
/// Verificar: abre un PDF y muestra cada firma con su estado, su frase llana y sus Detalles técnicos.
/// Recibe como parámetro la ruta del PDF.
/// </summary>
public sealed partial class VerificarViewModel(
    VerificarDocumento verificar,
    MesaViewModel mesa,
    IFilePicker selector,
    IDispatcher despachador,
    INavigationService navegacion,
    IRecentDocumentsStore almacenDeRecientes,
    IResolutorDeDocumentos resolutor) : ObservableObject, INavegable
{
    private static readonly string[] Meses =
        ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];

    // Lo que guarda el reciente (en Android, una URI content://) y la ruta local que se verifica.
    private string _rutaDelReciente = string.Empty;
    private string _ruta = string.Empty;
    private SalidaDeError _salida;

    /// <summary>Verificar se abrió desde Colocar («Ver firmas»): su salida es volver allí, no a la Mesa.</summary>
    private bool VuelveAColocar { get; set; }

    public string Titulo { get; } = Textos.Verificar_Titulo;

    public string VolverTexto { get; private set; } = Textos.Verificar_VolverAFirmar;

    public string AbrirOtroTexto { get; } = Textos.Verificar_AbrirOtro;

    public string DropZoneTitle { get; } = Textos.Verify_DropZoneTitle;

    public string DropZoneBefore { get; } = Textos.Verify_DropZoneBefore;

    public string DropZoneChoose { get; } = Textos.Verify_DropZoneChoose;

    public string DropZoneRelease { get; } = Textos.Mesa_Soltar;

    public string SinFirmasTitulo { get; } = Textos.Verificar_SinFirmasTitulo;

    public string SinFirmasAyuda { get; } = Textos.Verificar_SinFirmasAyuda;

    public string FirmarEsteTexto { get; } = Textos.Verificar_FirmarEste;

    public string ContrasenaPdfEtiqueta { get; } = Textos.Confirmar_ContrasenaPdfEtiqueta;

    public string ComprobarDeNuevoTexto { get; } = Textos.Verificar_ComprobarDeNuevo;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtitulo), nameof(HayArchivo), nameof(HasNoFile))]
    private string _nombreDelArchivo = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtitulo))]
    private string _resumen = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayFirmas), nameof(SinFirmas))]
    private IReadOnlyList<FirmaDeVerificacion> _firmas = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayFirmas), nameof(SinFirmas))]
    private bool _verificado;

    [ObservableProperty]
    private bool _verificando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError), nameof(HayFirmas), nameof(SinFirmas))]
    private string? _errorFrase;

    [ObservableProperty]
    private string _errorPalabra = string.Empty;

    [ObservableProperty]
    private GravedadDeError _errorGravedad = GravedadDeError.Error;

    [ObservableProperty]
    private string _errorSalida = string.Empty;

    [ObservableProperty]
    private bool _pideContrasenaPdf;

    [ObservableProperty]
    private string _contrasenaPdf = string.Empty;

    /// <summary>"Acta.pdf · 3 firmas: 1 válida, 1 no comprobada, 1 con cambios".</summary>
    public string Subtitulo => Formato.Aplicar(Textos.Verificar_ResumenSubtitulo, NombreDelArchivo, Resumen);

    /// <summary>Si hay un documento abierto; sin él, Verificar solo muestra el título y "Abrir otro PDF".</summary>
    public bool HayArchivo => !string.IsNullOrEmpty(NombreDelArchivo);

    /// <summary>Sin documento abierto (desde la barra): el centro muestra la zona para soltar o elegir un PDF.</summary>
    public bool HasNoFile => !HayArchivo;

    public bool HayError => !string.IsNullOrEmpty(ErrorFrase);

    public bool HayFirmas => Verificado && !HayError && Firmas.Count > 0;

    public bool SinFirmas => Verificado && !HayError && Firmas.Count == 0;

    /// <inheritdoc />
    public async Task AlLlegarAsync(object? parametro)
    {
        // Antes de apilarse esta pantalla, la pila todavía acaba en la pantalla desde la que se abre.
        VuelveAColocar = navegacion.Pila[^1] == typeof(ColocarViewModel);
        VolverTexto = VuelveAColocar ? Textos.Verificar_VolverAColocar : Textos.Verificar_VolverAFirmar;

        if (parametro is null)
        {
            // Desde la barra de secciones no llega ningún archivo: la pantalla queda vacía, con «Abrir otro PDF».
            return;
        }

        _rutaDelReciente = (string)parametro;
        NombreDelArchivo = NombreDe(_rutaDelReciente);
        var local = await resolutor.ObtenerRutaLocalAsync(_rutaDelReciente).ConfigureAwait(true);
        if (local is null)
        {
            _ruta = _rutaDelReciente;
            // Un reciente que ya no existe sale de la lista: la Mesa se relee al volver.
            almacenDeRecientes.Guardar(PoliticaDeRecientes.Quitar(almacenDeRecientes.Leer(), _rutaDelReciente));
            MostrarError(new ConfirmarViewModel.DescripcionDeError(
                Textos.MovilVerificar_PalabraArchivoNoEncontrado,
                GravedadDeError.Aviso,
                Textos.Recientes_YaNoEncontramos,
                SalidaDeError.ElegirPdf));
            return;
        }

        _ruta = local;
        await VerificarAsync().ConfigureAwait(true);
    }

    /// <summary>El nombre que se muestra: el del reciente si lo hay (una URI no lleva nombre) o el del archivo.</summary>
    private string NombreDe(string ruta) =>
        almacenDeRecientes.Leer().FirstOrDefault(r => string.Equals(r.Ruta, ruta, StringComparison.OrdinalIgnoreCase))?.Nombre
        ?? Path.GetFileName(ruta);

    private async Task VerificarAsync()
    {
        Verificando = true;
        LimpiarError();
        var ruta = _ruta;
        var contrasena = PideContrasenaPdf && ContrasenaPdf.Length > 0 ? ContrasenaPdf : null;
        try
        {
            // Verificar lee el archivo y hace criptografía: fuera del hilo de la interfaz.
            var resultado = await Task.Run(() => verificar.Ejecutar(ruta, contrasena)).ConfigureAwait(true);
            await despachador.InvokeAsync(() => Aplicar(resultado)).ConfigureAwait(true);
        }
        finally
        {
            Verificando = false;
        }
    }

    private void Aplicar(ResultadoDeVerificacion resultado)
    {
        if (resultado.Error is { } error)
        {
            Firmas = [];
            Resumen = string.Empty;
            MostrarError(Describir(error));
            Verificado = true;
            return;
        }

        PideContrasenaPdf = false;
        ContrasenaPdf = string.Empty;
        var total = resultado.Firmas.Count;
        Firmas = [.. resultado.Firmas.Select(f => Presentar(f, total))];
        Resumen = Resumir(resultado.Firmas);
        Verificado = true;
    }

    private static ConfirmarViewModel.DescripcionDeError Describir(ErrorDeVerificacion error) => ConfirmarViewModel.Describir(error switch
    {
        ErrorDeVerificacion.PdfProtegido => ErrorDeFirma.PdfProtegido,
        ErrorDeVerificacion.ContrasenaPdfIncorrecta => ErrorDeFirma.ContrasenaPdfIncorrecta,
        ErrorDeVerificacion.PdfDanado => ErrorDeFirma.PdfDanado,
        _ => ErrorDeFirma.PdfIlegible,
    });

    private void MostrarError(ConfirmarViewModel.DescripcionDeError descripcion)
    {
        _salida = descripcion.Salida;
        ErrorPalabra = descripcion.Palabra;
        ErrorGravedad = descripcion.Gravedad;
        ErrorFrase = descripcion.Frase;
        ErrorSalida = ConfirmarViewModel.TextoDeSalida(descripcion.Salida);
    }

    private void LimpiarError()
    {
        _salida = SalidaDeError.Ninguna;
        ErrorFrase = null;
        ErrorSalida = string.Empty;
    }

    /// <summary>"3 firmas: 1 válida, 1 no comprobada, 1 con cambios", o "sin firmas".</summary>
    internal static string Resumir(IReadOnlyList<FirmaVerificada> firmas)
    {
        if (firmas.Count == 0)
        {
            return Textos.Verificar_ResumenSinFirmas;
        }

        static string Cuenta(int n, string una, string varias) => n == 1 ? una : Formato.Aplicar(varias, n);
        var partes = new List<string>();
        void Anadir(EstadoDeFirma estado, string una, string varias)
        {
            var n = firmas.Count(f => f.Estado == estado);
            if (n > 0)
            {
                partes.Add(Cuenta(n, una, varias));
            }
        }

        Anadir(EstadoDeFirma.Valida, Textos.Verificar_CuentaValidaUna, Textos.Verificar_CuentaValidaVarias);
        Anadir(EstadoDeFirma.NoComprobada, Textos.Verificar_CuentaNoComprobadaUna, Textos.Verificar_CuentaNoComprobadaVarias);
        Anadir(EstadoDeFirma.DocumentoModificado, Textos.Verificar_CuentaModificadaUna, Textos.Verificar_CuentaModificadaVarias);
        Anadir(EstadoDeFirma.NoValida, Textos.Verificar_CuentaNoValidaUna, Textos.Verificar_CuentaNoValidaVarias);
        return Formato.Aplicar(
            Textos.Verificar_ResumenTotal,
            Cuenta(firmas.Count, Textos.Verificar_ResumenUnaFirma, Textos.Verificar_ResumenVariasFirmas),
            string.Join(", ", partes));
    }

    private static FirmaDeVerificacion Presentar(FirmaVerificada f, int total)
    {
        var titular = f.Firmante?.Titular;
        var emisor = f.Firmante?.Emisor ?? string.Empty;
        var fecha = f.Hora is { } h ? FechaLarga(h.ToLocalTime()) : null;
        var palabra = f.Estado switch
        {
            EstadoDeFirma.Valida => Textos.Verificar_PalabraValida,
            EstadoDeFirma.NoComprobada => Textos.Verificar_PalabraNoComprobada,
            EstadoDeFirma.DocumentoModificado => Textos.Verificar_PalabraModificado,
            _ => Textos.Verificar_PalabraNoValida,
        };
        var numeracion = f.Pagina > 0
            ? Formato.Aplicar(Textos.Verificar_NumeracionConPagina, f.Numero, total, f.Pagina)
            : Formato.Aplicar(Textos.Verificar_Numeracion, f.Numero, total);
        var metadatos = f.Firmante is null
            ? string.Empty
            : fecha is null
                ? Formato.Aplicar(Textos.Verificar_MetaSinFecha, emisor)
                : Formato.Aplicar(Textos.Verificar_MetaFirmada, emisor, fecha);

        return new FirmaDeVerificacion(
            f.Estado,
            palabra,
            numeracion,
            Frase(f, titular ?? string.Empty, fecha),
            metadatos,
            Detalles(f));
    }

    private static string Frase(FirmaVerificada f, string titular, string? fecha) => f.Estado switch
    {
        // Fuera de la 1.0 (ADR 0006): no se produce hasta que vuelva la comprobación de revocación; se conserva a propósito.
        EstadoDeFirma.Valida => fecha is null
            ? Formato.Aplicar(Textos.Verificar_FraseValidaSinFecha, titular)
            : Formato.Aplicar(Textos.Verificar_FraseValida, titular, fecha),
        EstadoDeFirma.NoComprobada => Formato.Aplicar(
            f.Motivo == MotivoDelEstado.AutoridadDesconocida ? Textos.Verificar_FraseAutoridadDesconocida : Textos.Verificar_FraseRevocacionNoComprobada,
            titular),
        EstadoDeFirma.DocumentoModificado => titular.Length == 0
            ? Textos.Verificar_FraseModificadoSinTitular
            : Formato.Aplicar(Textos.Verificar_FraseModificado, titular),
        _ => Formato.Aplicar(
            f.Motivo switch
            {
                // Fuera de la 1.0 (ADR 0006): no se produce hasta que vuelva la comprobación de revocación; se conserva a propósito.
                MotivoDelEstado.CertificadoRevocado => Textos.Verificar_FraseRevocado,
                MotivoDelEstado.CertificadoAunNoVigente => Textos.Verificar_FraseAunNoVigente,
                MotivoDelEstado.CertificadoSinUsoDeFirma => Textos.Verificar_FraseSinUsoDeFirma,
                _ => Textos.Verificar_FraseVencido,
            },
            titular),
    };

    private static IReadOnlyList<DetalleTecnico> Detalles(FirmaVerificada f)
    {
        var hash = f.Hash switch
        {
            AlgoritmoHash.Sha256 => "SHA-256",
            AlgoritmoHash.Sha384 => "SHA-384",
            AlgoritmoHash.Sha512 => "SHA-512",
            _ => f.OidResumen ?? string.Empty,
        };
        var algoritmo = Algoritmo(f);
        var huella = f.Huella is { Length: > 4 } b
            ? $"{hash} · {Convert.ToHexStringLower(b[..2])}…{Convert.ToHexStringLower(b[^2..])}"
            : hash;
        var hora = f.Hora is not { } h || !f.HoraConSello
            ? Textos.Verificar_HoraDeclarada
            : Formato.Aplicar(Textos.Verificar_HoraConSello, h.ToLocalTime().ToString("dd/MM/yyyy, HH:mm", CultureInfo.InvariantCulture));
        return
        [
            new(Textos.Verificar_DetalleFormato, Nivel(f.Nivel)),
            new(Textos.Verificar_DetalleAlgoritmo, $"{algoritmo} · {hash}"),
            new(Textos.Verificar_DetalleHash, huella),
            new(Textos.Verificar_DetalleEmisor, f.Firmante?.Emisor ?? string.Empty),
            new(Textos.Verificar_DetalleSerie, f.Firmante?.NumeroSerie ?? string.Empty),
            new(Textos.Verificar_DetalleHora, hora),
        ];
    }

    /// <summary>"RSA 2048" o "ECDSA P-256"; si la clave no se reconoce, el nombre del algoritmo o su OID.</summary>
    private static string Algoritmo(FirmaVerificada f) => f.Clave switch
    {
        { Algoritmo: AlgoritmoDeClave.Rsa, Bits: > 0 } rsa => $"RSA {rsa.Bits}",
        { Algoritmo: AlgoritmoDeClave.Ecdsa, Curva: { } curva } => $"ECDSA {curva}",
        _ => f.OidFirma switch
        {
            "1.2.840.113549.1.1.1" or "1.2.840.113549.1.1.11" or "1.2.840.113549.1.1.12" or "1.2.840.113549.1.1.13" => "RSA",
            { } oid when oid.StartsWith("1.2.840.10045.", StringComparison.Ordinal) => "ECDSA",
            { } oid => oid,
            null => string.Empty,
        },
    };

    private static string Nivel(NivelDeFirma nivel) => nivel switch
    {
        NivelDeFirma.PadesBB => "PAdES B-B",
        NivelDeFirma.PadesBT => "PAdES B-T",
        NivelDeFirma.PadesBLT => "PAdES B-LT",
        NivelDeFirma.PadesBLTA => "PAdES B-LTA",
        _ => Textos.Verificar_NivelPkcs7,
    };

    private static string FechaLarga(DateTimeOffset f) =>
        string.Create(CultureInfo.InvariantCulture, $"{f.Day} de {Meses[f.Month - 1]} de {f.Year}");

    /// <summary>"Comprobar de nuevo" con la contraseña escrita del PDF.</summary>
    [RelayCommand]
    private Task ComprobarConContrasenaAsync() => VerificarAsync();

    /// <summary>La salida del error mostrado: elegir otro PDF o escribir la contraseña.</summary>
    [RelayCommand]
    private async Task SalidaAsync()
    {
        var salida = _salida;
        LimpiarError();
        if (salida == SalidaDeError.EscribirContrasenaPdf)
        {
            PideContrasenaPdf = true;
        }
        else
        {
            await AbrirOtroAsync().ConfigureAwait(true);
        }
    }

    /// <summary>"Abrir otro PDF": elige uno y lo verifica en esta misma pantalla.</summary>
    [RelayCommand]
    private async Task AbrirOtroAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await OpenAsync(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>Verifica en esta misma pantalla el PDF elegido o soltado en la zona.</summary>
    /// <param name="path">El PDF.</param>
    public async Task OpenAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        _ruta = path;
        _rutaDelReciente = path;
        NombreDelArchivo = Path.GetFileName(path);
        PideContrasenaPdf = false;
        ContrasenaPdf = string.Empty;
        await VerificarAsync().ConfigureAwait(true);
    }

    /// <summary>"Firmar este documento": sigue el mismo camino que abrir el PDF en la Mesa.</summary>
    [RelayCommand]
    private Task FirmarEsteAsync() => mesa.AbrirPdfAsync(_ruta);

    /// <summary>"Volver a Firmar" (a la Mesa) o "Volver a Colocar" (si se abrió desde Colocar).</summary>
    [RelayCommand]
    private Task VolverAsync() => VuelveAColocar ? navegacion.VolverAsync() : navegacion.VolverALaMesaAsync();

    /// <summary>
    /// Esc o la tecla Atrás: solo si se abrió desde Colocar, vuelve allí. Desde la barra o la Mesa no hace nada, como antes.
    /// </summary>
    [RelayCommand(CanExecute = nameof(VuelveAColocar))]
    private Task AtrasAsync() => navegacion.VolverAsync();
}
