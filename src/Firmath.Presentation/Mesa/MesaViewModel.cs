using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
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
    CertificadoEnSesion sesion,
    INavigationService navegacion,
    IRecentDocumentsStore almacenDeRecientes,
    IClock reloj)
    : ObservableObject
{
    private static readonly CultureInfo Espanol = CultureInfo.GetCultureInfo("es-ES");

    /// <summary>Título de la tarjeta principal.</summary>
    public string Titulo { get; } = Textos.Mesa_Titulo;

    /// <summary>Los tres pasos, en una frase.</summary>
    public string Indicacion { get; } = Textos.Mesa_Indicacion;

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

    [RelayCommand]
    private async Task ElegirPdfAsync()
    {
        if (await selector.ElegirPdfAsync().ConfigureAwait(true) is { } ruta)
        {
            await AbrirPdfAsync(ruta).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Abre el PDF elegido o soltado en la Mesa. Sin certificado en esta sesión, pasa antes por Importar
    /// y sigue con el PDF al terminar.
    /// </summary>
    public Task AbrirPdfAsync(string ruta)
    {
        ArgumentNullException.ThrowIfNull(ruta);
        Arrastrando = false;
        return sesion.HayCertificado
            ? navegacion.NavigateTo<ConfirmarViewModel>(ruta)
            : navegacion.NavigateTo<ImportarCertificadoViewModel>(ruta);
    }
}
