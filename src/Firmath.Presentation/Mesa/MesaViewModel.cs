// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Mesa;

/// <summary>Un firmado reciente tal como se muestra en la Mesa.</summary>
/// <param name="Ruta">Dónde está el firmado.</param>
/// <param name="Nombre">El nombre del archivo.</param>
/// <param name="Donde">"Página 3" o "Sin firma visible".</param>
/// <param name="Cuando">"Hoy, 10:42", "Ayer, 16:05" o "6 nov.".</param>
/// <param name="Aria">La descripción que leen los lectores de pantalla.</param>
/// <param name="Separador">Si la fila lleva línea debajo (todas menos la última).</param>
public sealed record RecienteDeMesa(string Ruta, string Nombre, string Donde, string Cuando, string Aria, bool Separador);

/// <summary>La Mesa: pantalla principal y raíz de la navegación.</summary>
public sealed partial class MesaViewModel(
    IFilePicker selector,
    AbrirPdf abrir,
    CertificadoEnSesion sesion,
    INavigationService navegacion,
    IRecentDocumentsStore almacenDeRecientes,
    IClock reloj,
    GestionarCertificados certificados,
    Colocar.ContinuarConElPdf continuar,
    TarjetaDelCertificado tarjeta) : ObservableObject
{
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");
    private string _rutaPendiente = string.Empty;
    private SalidaDeError _salida;

    /// <summary>Título de la tarjeta principal.</summary>
    public string Titulo { get; } = Textos.Mesa_Titulo;

    /// <summary>La tarjeta del certificado predeterminado: su estado y adónde lleva (Mis certificados o Importar).</summary>
    public TarjetaDelCertificado Tarjeta { get; } = tarjeta;

    /// <summary>"Paso 1 de 3 · Abre el PDF", bajo el título.</summary>
    public string LineaDePaso { get; } = Textos.Mesa_LineaDePaso;

    /// <summary>Texto de "Firmados hace poco" cuando aún no hay ninguno.</summary>
    public string SinRecientes { get; } = Textos.Mesa_SinRecientes;

    /// <summary>"Firmados hace poco".</summary>
    public string TituloRecientes { get; } = Textos.Recientes_Titulo;

    /// <summary>Los últimos firmados, el más reciente primero. Se recarga al volver a la Mesa.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayRecientes))]
    private IReadOnlyList<RecienteDeMesa> _recientes = [];

    /// <summary>Si hay algún firmado que listar; si no, se muestra <see cref="SinRecientes"/>.</summary>
    public bool HayRecientes => Recientes.Count > 0;

    /// <summary>Vuelve a leer los recientes del almacén. La Mesa lo hace cada vez que se muestra.</summary>
    public void RecargarRecientes()
    {
        var ahora = reloj.Ahora.ToLocalTime();
        var lista = almacenDeRecientes.Leer();
        Recientes = [.. lista.Select((r, i) => Presentar(r, ahora, i < lista.Count - 1))];
    }

    /// <summary>Abre el firmado reciente en Verificar. Si ya no existe, Verificar lo explica y lo quita de la lista.</summary>
    [RelayCommand]
    private Task AbrirRecienteAsync(RecienteDeMesa reciente) =>
        navegacion.NavigateTo<Verificar.VerificarViewModel>(reciente.Ruta);

    private static RecienteDeMesa Presentar(RecienteDeFirmado r, DateTimeOffset ahora, bool separador)
    {
        var donde = r.Pagina is { } pagina
            ? Formato.Aplicar(Textos.Recientes_Pagina, pagina)
            : Textos.Recientes_SinFirmaVisible;
        var cuando = Cuando(r.Fecha.ToLocalTime(), ahora);
        return new RecienteDeMesa(
            r.Ruta,
            r.Nombre,
            donde,
            cuando,
            Formato.Aplicar(Textos.Recientes_Aria, r.Nombre, donde, cuando),
            separador);
    }

    private static string Cuando(DateTimeOffset fecha, DateTimeOffset ahora)
    {
        var hoy = ahora.Date;
        var hora = fecha.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (fecha.Date == hoy)
        {
            return Formato.Aplicar(Textos.Recientes_Hoy, hora);
        }

        if (fecha.Date == hoy.AddDays(-1))
        {
            return Formato.Aplicar(Textos.Recientes_Ayer, hora);
        }

        return fecha.ToString("d MMM.", Espanol);
    }

    public string ZonaTitulo { get; } = Textos.Mesa_ZonaTitulo;

    public string ZonaAntes { get; } = Textos.Mesa_ZonaAntes;

    public string ZonaElegir { get; } = Textos.Mesa_ZonaElegir;

    public string ZonaSoltar { get; } = Textos.Mesa_Soltar;

    /// <summary>"¿Recibiste un PDF firmado? Verifícalo".</summary>
    public string VerificarEnlace { get; } = Textos.Verificar_Enlace;

    public string ContrasenaPdfEtiqueta { get; } = Textos.Confirmar_ContrasenaPdfEtiqueta;

    public string AbrirPdfTexto { get; } = Textos.Abrir_AbrirPdf;

    /// <summary>Elige un PDF recibido y abre Verificar con él.</summary>
    [RelayCommand]
    private async Task VerificarAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await navegacion.NavigateTo<Verificar.VerificarViewModel>(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>Mientras se arrastra un archivo sobre la zona (borde en tinta y fondo lavado).</summary>
    [ObservableProperty]
    private bool _arrastrando;

    /// <summary>
    /// Pone al día la tarjeta del certificado. Si en esta sesión aún no hay certificado elegido, toma el predeterminado
    /// de los recordados (que no esté vencido).
    /// </summary>
    public void Actualizar()
    {
        var lista = certificados.Listar();
        if (!sesion.HayCertificado
            && lista.FirstOrDefault(c => c.Predeterminado && c.Estado != EstadoDeCertificado.Vencido) is { } predeterminado)
        {
            sesion.Elegir(predeterminado.Guardado.Pkcs12, predeterminado.Datos);
        }

        Tarjeta.Actualizar();
        ActualizarAviso();
    }

    /// <summary>
    /// Avisa de un certificado que vence pronto: el activo si es ese, o si no, el que antes venza entre los recordados
    /// y el activo. Con un solo certificado recordado el aviso no lo nombra; con varios, dice de quién es.
    /// </summary>
    private void ActualizarAviso()
    {
        var recordados = certificados.Listar();
        var candidatos = recordados.Select(c => c.Datos).ToList();
        if (sesion.Datos is { } activo && candidatos.All(c => c.Huella != activo.Huella))
        {
            candidatos.Add(activo);
        }

        var prontos = candidatos.Where(d => certificados.EstadoDe(d) == EstadoDeCertificado.VencePronto).ToList();
        if (prontos.Count == 0)
        {
            AvisoDeVencimiento = string.Empty;
            return;
        }

        var elegido = sesion.Datos is { } actual && prontos.Any(p => p.Huella == actual.Huella)
            ? actual
            : prontos.MinBy(d => d.ValidoHasta)!;
        var fecha = FechasEnEspanol.Larga(elegido.ValidoHasta);
        var aviso = recordados.Count > 1
            ? Formato.Aplicar(Textos.Certificados_AvisoVarios, elegido.Titular, fecha)
            : Formato.Aplicar(Textos.Certificados_AvisoUno, fecha);
        AvisoDeVencimiento = $"{aviso} {Textos.Certificados_AvisoResto}";
    }

    /// <summary>El aviso de que el certificado vence pronto, o vacío si no hay ninguno que venza dentro de <see cref="GestionarCertificados.DiasDeAviso"/> días.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayAvisoDeVencimiento))]
    private string _avisoDeVencimiento = string.Empty;

    /// <summary>Si hay aviso de vencimiento que mostrar.</summary>
    public bool HayAvisoDeVencimiento => AvisoDeVencimiento.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string? _errorFrase;

    [ObservableProperty]
    private string _errorPalabra = string.Empty;

    [ObservableProperty]
    private GravedadDeError _errorGravedad = GravedadDeError.Error;

    [ObservableProperty]
    private string _errorSalida = string.Empty;

    /// <summary>Si hay que escribir la contraseña de apertura del PDF que no se pudo abrir.</summary>
    [ObservableProperty]
    private bool _pideContrasenaPdf;

    [ObservableProperty]
    private string _contrasenaPdf = string.Empty;

    public bool HayError => !string.IsNullOrEmpty(ErrorFrase);

    [RelayCommand]
    private async Task ElegirPdfAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await AbrirPdfAsync(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Abre el PDF elegido o soltado en la Mesa. Si no se puede abrir, el error se muestra aquí, con su salida.
    /// Si se abre, sin certificado en esta sesión pasa antes por Importar y sigue con el PDF al terminar.
    /// </summary>
    /// <param name="ruta">El PDF.</param>
    /// <param name="contrasenaPdf">La contraseña de apertura, si el usuario la escribió.</param>
    public async Task AbrirPdfAsync(string ruta, string? contrasenaPdf = null)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        Arrastrando = false;
        LimpiarError();
        var pdf = new PdfParaFirmar(ruta, contrasenaPdf);

        // Abrir el PDF lee el archivo y puede reparar su estructura: fuera del hilo de la interfaz.
        var apertura = await Task.Run(() => abrir.Ejecutar(pdf.Ruta, pdf.ContrasenaPdf)).ConfigureAwait(true);
        if (apertura.Fallo is { } fallo)
        {
            var descripcion = DescribirApertura(fallo);
            _rutaPendiente = ruta;
            MostrarError(descripcion);
            ContrasenaPdf = string.Empty;

            // El error se ve en la Mesa: si el PDF se abrió desde Verificar, se vuelve a la Mesa.
            await navegacion.VolverALaMesaAsync().ConfigureAwait(true);
            return;
        }

        PideContrasenaPdf = false;
        ContrasenaPdf = string.Empty;
        Actualizar();
        await (sesion.HayCertificado
            ? continuar.EjecutarAsync(pdf)
            : navegacion.NavigateTo<ImportarCertificadoViewModel>(pdf)).ConfigureAwait(true);
    }

    /// <summary>"Abrir PDF" con la contraseña escrita en la Mesa.</summary>
    [RelayCommand]
    private Task AbrirConContrasenaAsync() => AbrirPdfAsync(_rutaPendiente, ContrasenaPdf);

    /// <summary>La salida del error mostrado: escribir la contraseña o elegir otro PDF.</summary>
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
            await ElegirPdfAsync().ConfigureAwait(true);
        }
    }

    /// <summary>Palabra, gravedad, frase y salida de cada error al abrir el PDF.</summary>
    internal static ConfirmarViewModel.DescripcionDeError DescribirApertura(FalloPdf fallo) => fallo switch
    {
        FalloPdf.Protegido => ConfirmarViewModel.Describir(ErrorDeFirma.PdfProtegido),
        FalloPdf.ContrasenaIncorrecta => ConfirmarViewModel.Describir(ErrorDeFirma.ContrasenaPdfIncorrecta),
        FalloPdf.Ilegible => new(Textos.Error_PalabraArchivoNoValido, GravedadDeError.Error, Textos.Abrir_ErrorNoEsPdf, SalidaDeError.ElegirPdf),
        _ => ConfirmarViewModel.Describir(ErrorDeFirma.PdfDanado),
    };

    /// <summary>
    /// Muestra en la Mesa que el archivo recibido no se pudo leer. Su salida abre el selector de PDF; un certificado
    /// se importa desde Mis certificados, como indica la frase.
    /// </summary>
    public void MostrarArchivoRecibidoNoLeido() =>
        MostrarError(new(Textos.Error_PalabraArchivoNoLeido, GravedadDeError.Error, Textos.Abrir_ErrorArchivoRecibido, SalidaDeError.ElegirPdf));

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
}
