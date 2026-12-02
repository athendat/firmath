// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Certificados;

/// <summary>Un certificado recordado, tal como lo muestra Mis certificados.</summary>
public sealed partial class CertificadoItem(
    CertificadoListado certificado,
    IRelayCommand usarPorDefecto,
    IRelayCommand pedirQuitar,
    IRelayCommand confirmarQuitar,
    IRelayCommand cancelarQuitar) : ObservableObject
{
    public string Huella { get; } = certificado.Datos.Huella;

    public string Titular { get; } = certificado.Datos.Titular;

    /// <summary>«Persona natural · Softel».</summary>
    public string TipoYEmisor { get; } = Formato.Aplicar(
        Textos.Certificados_TipoYEmisor,
        certificado.Datos.Tipo switch
        {
            TipoDeTitular.PersonaNatural => Textos.Tipo_PersonaNatural,
            TipoDeTitular.PersonaJuridica => Textos.Tipo_PersonaJuridica,
            _ => Textos.Tipo_SinDeterminar,
        },
        certificado.Datos.Emisor);

    /// <summary>«Vigente», «Vence pronto» o «Vencido».</summary>
    public string Palabra { get; } = certificado.Estado switch
    {
        EstadoDeCertificado.Vigente => Textos.Certificados_PalabraVigente,
        EstadoDeCertificado.VencePronto => Textos.Certificados_PalabraVencePronto,
        _ => Textos.Certificados_PalabraVencido,
    };

    /// <summary>La frase que sigue a la palabra (con la fecha).</summary>
    public string Texto { get; } = Formato.Aplicar(
        certificado.Estado switch
        {
            EstadoDeCertificado.Vigente => Textos.Certificados_TextoVigente,
            EstadoDeCertificado.VencePronto => Textos.Certificados_TextoVencePronto,
            _ => Textos.Certificados_TextoVencido,
        },
        FechasEnEspanol.Larga(certificado.Datos.ValidoHasta));

    public bool Predeterminado { get; } = certificado.Predeterminado;

    /// <summary>Vence pronto: borde y señal en ámbar.</summary>
    public bool EsAmbar { get; } = certificado.Estado == EstadoDeCertificado.VencePronto;

    public bool EsVencido { get; } = certificado.Estado == EstadoDeCertificado.Vencido;

    public bool EsVigente { get; } = certificado.Estado == EstadoDeCertificado.Vigente;

    /// <summary>«Usar por defecto» solo se ofrece si sirve para firmar y aún no es el predeterminado.</summary>
    public bool PuedeUsarPorDefecto { get; } = certificado.Estado != EstadoDeCertificado.Vencido && !certificado.Predeterminado;

    public string PredeterminadoTexto { get; } = Textos.Certificados_Predeterminado;

    public string UsarPorDefectoTexto { get; } = Textos.Certificados_UsarPorDefecto;

    public string QuitarTexto { get; } = Textos.Certificados_Quitar;

    public string CancelarTexto { get; } = Textos.Certificados_Cancelar;

    /// <summary>«¿Quitar el certificado de {titular}, que vence el {fecha}? …» (o «venció» si ya está vencido).</summary>
    public string ConfirmarQuitarTexto { get; } = Formato.Aplicar(
        certificado.Estado == EstadoDeCertificado.Vencido ? Textos.Certificados_ConfirmarQuitarVencio : Textos.Certificados_ConfirmarQuitarVence,
        certificado.Datos.Titular,
        FechasEnEspanol.Larga(certificado.Datos.ValidoHasta));

    public IRelayCommand UsarPorDefectoCommand { get; } = usarPorDefecto;

    /// <summary>Abre la confirmación de la fila; no quita nada.</summary>
    public IRelayCommand QuitarCommand { get; } = pedirQuitar;

    /// <summary>Quita de verdad, una vez confirmado.</summary>
    public IRelayCommand ConfirmarQuitarCommand { get; } = confirmarQuitar;

    /// <summary>Cierra la confirmación de la fila sin quitar nada.</summary>
    public IRelayCommand CancelarQuitarCommand { get; } = cancelarQuitar;

    /// <summary>Si la fila muestra la confirmación en lugar de sus botones.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEnConfirmacion))]
    private bool _enConfirmacion;

    /// <summary>Lo contrario de <see cref="EnConfirmacion"/>, para mostrar los botones de la fila en el móvil (sin convertidor inverso).</summary>
    public bool NoEnConfirmacion => !EnConfirmacion;
}

/// <summary>La fila cuya confirmación de quitar se cerró sin quitarla.</summary>
public sealed class ConfirmacionCanceladaEventArgs(string huella) : EventArgs
{
    /// <summary>La huella de la fila.</summary>
    public string Huella { get; } = huella;
}

/// <summary>
/// Mis certificados: los certificados recordados con su estado; elegir el predeterminado, quitarlos o añadir otro.
/// Recibe como parámetro la ruta del PDF que se quería firmar (o nada), para seguir con él al elegir uno.
/// </summary>
public sealed partial class CertificadosViewModel(
    GestionarCertificados gestion,
    CertificadoEnSesion sesion,
    INavigationService navegacion,
    Colocar.ContinuarConElPdf continuar,
    ITextosDeCertificados textos) : ObservableObject, INavegable, IAtrasConsumible
{
    private PdfParaFirmar? _pdfPendiente;

    /// <summary>La huella cuya fila muestra la confirmación de quitar; nula si no hay ninguna abierta. La vista enfoca con ella.</summary>
    [ObservableProperty]
    private string? _huellaPendienteDeQuitar;

    /// <summary>
    /// Se cerró la confirmación de una fila sin quitarla (Cancelar, Esc o Atrás). La vista devuelve el foco a su «Quitar».
    /// </summary>
    public event EventHandler<ConfirmacionCanceladaEventArgs>? ConfirmacionCancelada;

    public string Titulo { get; } = Textos.Certificados_Titulo;

    public string Indicacion { get; } = textos.Indicacion;

    public string VolverTexto { get; } = Textos.Certificados_Volver;

    public string AnadirTexto { get; } = textos.Anadir;

    public string PredeterminadoTexto { get; } = Textos.Certificados_Predeterminado;

    public string UsarPorDefectoTexto { get; } = Textos.Certificados_UsarPorDefecto;

    public string QuitarTexto { get; } = Textos.Certificados_Quitar;

    public string VacioTexto { get; } = Textos.Certificados_Vacio;

    [ObservableProperty]
    private IReadOnlyList<CertificadoItem> _certificados = [];

    [ObservableProperty]
    private bool _hayCertificados;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string? _errorFrase;

    public bool HayError => !string.IsNullOrEmpty(ErrorFrase);

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        _pdfPendiente = parametro switch
        {
            PdfParaFirmar pdf => pdf,
            string ruta => new PdfParaFirmar(ruta),
            _ => null,
        };
        Actualizar();
        return Task.CompletedTask;
    }

    /// <summary>Vuelve a leer los certificados recordados; la vista lo llama cada vez que se muestra.</summary>
    public void Actualizar()
    {
        // Las filas se rehacen sin confirmación: la que estuviera abierta ya no existe para la pantalla.
        HuellaPendienteDeQuitar = null;
        Certificados = [.. gestion.Listar().Select(c => new CertificadoItem(
            c,
            new AsyncRelayCommand(() => UsarPorDefectoAsync(c.Datos.Huella)),
            new RelayCommand(() => PedirQuitar(c.Datos.Huella)),
            new RelayCommand(() => ConfirmarQuitar(c.Datos.Huella)),
            new RelayCommand(CancelarQuitar)))];
        HayCertificados = Certificados.Count > 0;
    }

    /// <summary>Solo una fila a la vez puede estar en confirmación: pedir otra cierra la anterior.</summary>
    private void PedirQuitar(string huella) => HuellaPendienteDeQuitar = huella;

    /// <summary>
    /// Quita la fila confirmada. Antes cierra su confirmación, también si el almacén falla: así la fila y este ViewModel
    /// siempre coinciden.
    /// </summary>
    private void ConfirmarQuitar(string huella)
    {
        HuellaPendienteDeQuitar = null;
        Quitar(huella);
    }

    /// <summary>Cierra la confirmación abierta, si la hay, sin quitar nada, y avisa a la vista de qué fila era.</summary>
    private void CancelarQuitar()
    {
        if (HuellaPendienteDeQuitar is not { } huella)
        {
            return;
        }

        HuellaPendienteDeQuitar = null;
        ConfirmacionCancelada?.Invoke(this, new ConfirmacionCanceladaEventArgs(huella));
    }

    /// <inheritdoc />
    public bool AlPulsarAtras()
    {
        if (HuellaPendienteDeQuitar is null)
        {
            return false;
        }

        CancelarQuitar();
        return true;
    }

    /// <summary>Única sincronización: cada fila muestra la confirmación solo si es la pendiente.</summary>
    partial void OnHuellaPendienteDeQuitarChanged(string? value)
    {
        foreach (var c in Certificados)
        {
            c.EnConfirmacion = c.Huella == value;
        }
    }

    private async Task UsarPorDefectoAsync(string huella)
    {
        ErrorFrase = null;
        try
        {
            gestion.MarcarPredeterminado(huella);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorFrase = Textos.Certificados_ErrorAlCambiar;
            return;
        }

        // El predeterminado es con el que se firma.
        if (gestion.Predeterminado() is { } elegido && elegido.Datos.Huella == huella)
        {
            sesion.Elegir(elegido.Guardado.Pkcs12, elegido.Datos);
        }

        Actualizar();
        if (_pdfPendiente is { } pdf)
        {
            await continuar.EjecutarAsync(pdf).ConfigureAwait(true);
        }
    }

    private void Quitar(string huella)
    {
        ErrorFrase = null;
        try
        {
            gestion.Quitar(huella);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorFrase = Textos.Certificados_ErrorAlCambiar;
            return;
        }

        // Si era el que se iba a usar para firmar, se pasa al predeterminado que quede, o a ninguno.
        if (sesion.Datos?.Huella == huella)
        {
            sesion.Limpiar();
            if (gestion.Predeterminado() is { Estado: not EstadoDeCertificado.Vencido } siguiente)
            {
                sesion.Elegir(siguiente.Guardado.Pkcs12, siguiente.Datos);
            }
        }

        Actualizar();
    }

    /// <summary>«Añadir certificado» lleva a Importar, que sigue con el PDF pendiente si lo hay.</summary>
    [RelayCommand]
    private Task AnadirAsync() => navegacion.NavigateTo<ImportarCertificadoViewModel>(_pdfPendiente);

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();
}
