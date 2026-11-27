// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Verificar;

namespace Firmath.Presentation.Colocar;

/// <summary>La esquina del recuadro que se arrastra para cambiar su tamaño.</summary>
public enum EsquinaDelRecuadro { ArribaIzquierda, ArribaDerecha, AbajoIzquierda, AbajoDerecha }

/// <summary>Una miniatura de la columna de páginas. La imagen llega cuando el visor la termina.</summary>
public sealed partial class MiniaturaDePagina : ObservableObject
{
    internal MiniaturaDePagina(int numero, double ancho, double alto)
    {
        Numero = numero;
        Etiqueta = Formato.Aplicar(Textos.Colocar_Pagina, numero);
        Texto = numero.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Ancho = ancho;
        Alto = alto;
    }

    /// <summary>La página, de 1 a n.</summary>
    public int Numero { get; }

    /// <summary>"Página 3", para los lectores de pantalla.</summary>
    public string Etiqueta { get; }

    /// <summary>"3", bajo la miniatura.</summary>
    public string Texto { get; }

    /// <summary>Ancho de la página tal como se ve, en puntos.</summary>
    public double Ancho { get; }

    /// <summary>Alto de la página tal como se ve, en puntos.</summary>
    public double Alto { get; }

    /// <summary>El PNG de la miniatura, o null mientras se dibuja (o si el visor no pudo).</summary>
    [ObservableProperty]
    private byte[]? _imagen;

    /// <summary>Si es la página que se está viendo (borde de 2 px en tinta).</summary>
    [ObservableProperty]
    private bool _actual;
}

/// <summary>Un campo de firma que ya está en la página visible, en puntos de la página tal como se ve.</summary>
public sealed record FirmaExistenteEnPagina(double X, double Y, double Ancho, double Alto, string Etiqueta);

/// <summary>
/// Colocar ("Paso 2 de 3"): las páginas del PDF, el recuadro de la apariencia (se pone con un clic, se mueve con el
/// ratón o las flechas y se redimensiona desde las esquinas) o la firma invisible. Todas las medidas que expone van en
/// puntos PDF de la página tal como se ve, con el origen arriba a la izquierda: la vista solo convierte sus píxeles a
/// esas medidas. ColocarFirma valida cada posición y la convierte al espacio del PDF.
/// </summary>
public sealed partial class ColocarViewModel(
    AbrirPdf abrir,
    ColocarFirma colocar,
    VerificarDocumento verificar,
    CrearApariencia apariencias,
    IPdfPageRenderer paginas,
    ISettingsStore almacenDeAjustes,
    IRutasDeUsuario rutas,
    INavigationService navegacion,
    ITextosDeColocar textos,
    IAppearanceRenderer renderizador,
    IClock reloj,
    CertificadoEnSesion sesion) : ObservableObject, INavegable, IAlVolver
{
    /// <summary>Ancho con el que aparece la apariencia al hacer clic (2,5 pulgadas).</summary>
    internal const double AnchoInicial = 180;

    /// <summary>Lo más pequeña que puede quedar la apariencia.</summary>
    internal const double AnchoMinimo = 36;

    /// <summary>Proporción de la apariencia si su PNG no dice otra (ancho / alto).</summary>
    private const double ProporcionPorDefecto = 2.5;

    /// <summary>Las páginas se dibujan al doble de su tamaño en pantalla al 100 %: nítidas hasta el 200 %.</summary>
    private const double PixelesPorPunto = 96.0 / 72.0 * 2;

    private const int AnchoDeMiniatura = 84 * 2;

    private string _ruta = string.Empty;
    private string? _contrasenaPdf;
    private DocumentoPdf? _documento;
    private Colocacion? _colocacion;
    private int _paginaDeLaFirma;
    private double _proporcion = ProporcionPorDefecto;
    private int[] _paginas = [];

    /// <summary>La apariencia está en la colocación recordada y el usuario no la ha puesto de nuevo.</summary>
    private bool _colocacionRecordada;

    /// <summary>Cada carga de la apariencia cambia el número; una regeneración que llega tarde no pisa a la nueva.</summary>
    private int _versionDeApariencia;

    public string Etapa { get; } = textos.Etapa;

    public string PasosAccesible { get; } = Textos.Colocar_Pasos;

    public string PasoAbrir { get; } = Textos.Colocar_PasoAbrir;

    public string PasoAbrirAccesible { get; } = Textos.Colocar_PasoAbrir + Textos.Colocar_PasoHecho;

    public string PasoColocar { get; } = Textos.Colocar_PasoColocar;

    public string PasoFirmar { get; } = Textos.Colocar_PasoFirmar;

    public string CancelarTexto { get; } = Textos.Colocar_Cancelar;

    public string PaginasAccesible { get; } = Textos.Colocar_Paginas;

    public string TuFirmaTitulo { get; } = Textos.Colocar_TuFirma;

    public string CambiarAparienciaTexto { get; } = textos.CambiarApariencia;

    public string InvisibleTexto { get; } = textos.InvisibleTexto;

    public string InvisibleAyuda { get; } = Textos.Colocar_InvisibleAyuda;

    public string AyudaMover { get; } = Textos.Colocar_AyudaMover;

    public string AyudaEncima { get; } = Textos.Colocar_AyudaEncima;

    public string ContinuarTexto { get; } = Textos.Colocar_Continuar;

    public string AtrasTexto { get; } = Textos.Colocar_Atras;

    public string RecuadroAccesible { get; } = textos.RecuadroAccesible;

    public string QuitarTexto { get; } = Textos.Colocar_Quitar;

    public string VerFirmasTexto { get; } = textos.VerFirmas;

    public string PaginaAnteriorTexto { get; } = Textos.MovilFirma_PaginaAnterior;

    public string PaginaSiguienteTexto { get; } = Textos.MovilFirma_PaginaSiguiente;

    public string PrimeraPaginaTexto { get; } = Textos.MovilFirma_PrimeraPagina;

    public string UltimaPaginaTexto { get; } = Textos.MovilFirma_UltimaPagina;

    public string NoAdmitePalabra { get; } = Textos.Error_PalabraNoAdmiteMasFirmas;

    public string NoAdmiteFrase { get; } = Textos.Confirmar_ErrorNoAdmiteMasFirmas;

    [ObservableProperty]
    private string _nombreDelDocumento = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<MiniaturaDePagina> _miniaturas = [];

    /// <summary>La página que se ve, de 1 a n.</summary>
    [ObservableProperty]
    private int _paginaVisible;

    /// <summary>El PNG de la página visible, con su color real; null mientras se dibuja o si el visor no pudo.</summary>
    [ObservableProperty]
    private byte[]? _imagenDePagina;

    /// <summary>Ancho de la página visible tal como se ve, en puntos.</summary>
    [ObservableProperty]
    private double _anchoDePagina;

    /// <summary>Alto de la página visible tal como se ve, en puntos.</summary>
    [ObservableProperty]
    private double _altoDePagina;

    /// <summary>Las firmas que ya hay en la página visible.</summary>
    [ObservableProperty]
    private IReadOnlyList<FirmaExistenteEnPagina> _firmasExistentes = [];

    /// <summary>El PNG de la apariencia guardada, para "Tu firma" y el recuadro.</summary>
    [ObservableProperty]
    private byte[]? _aparienciaPng;

    [ObservableProperty]
    private bool _firmarInvisible;

    [ObservableProperty]
    private double _recuadroX;

    [ObservableProperty]
    private double _recuadroY;

    [ObservableProperty]
    private double _recuadroAncho;

    [ObservableProperty]
    private double _recuadroAlto;

    /// <summary>El recuadro pisa una firma existente: la ayuda pasa a error (lacre) y no se puede continuar.</summary>
    [ObservableProperty]
    private bool _encimaDeOtraFirma;

    /// <summary>El documento tiene una certificación DocMDP P=1: no se puede firmar.</summary>
    [ObservableProperty]
    private bool _noAdmiteMasFirmas;

    [ObservableProperty]
    private bool _hayAvisoDeFirmas;

    /// <summary>"Este PDF ya tiene ".</summary>
    [ObservableProperty]
    private string _avisoAntes = string.Empty;

    /// <summary>"1 firma válida", en negrita y en el color del estado.</summary>
    [ObservableProperty]
    private string _avisoDestacado = string.Empty;

    /// <summary>" de Juan Ramos Gil. ".</summary>
    [ObservableProperty]
    private string _avisoDespues = string.Empty;

    /// <summary>El estado que da color al aviso: Válida si todas lo son; si no, el de la primera que no.</summary>
    [ObservableProperty]
    private EstadoDeFirma _avisoEstado;

    public bool HayApariencia => AparienciaPng is { Length: > 0 };

    /// <summary>Si hay recuadro puesto (en cualquier página).</summary>
    public bool HayRecuadro => _paginaDeLaFirma > 0;

    /// <summary>Si el recuadro se ve: está en la página visible y no se eligió la firma invisible.</summary>
    public bool RecuadroVisible => HayRecuadro && !FirmarInvisible && _paginaDeLaFirma == PaginaVisible;

    /// <summary>Si un clic en la página pone la apariencia.</summary>
    public bool PuedeColocar => !NoAdmiteMasFirmas && HayApariencia && !FirmarInvisible && _documento is not null;

    /// <summary>La pista sobre la hoja; también es el nombre accesible de la hoja.</summary>
    public string Pista => FirmarInvisible
        ? Textos.Colocar_PistaInvisible
        : HayRecuadro
            ? Formato.Aplicar(_colocacionRecordada ? textos.PistaRecordada : textos.PistaColocada, _paginaDeLaFirma)
            : textos.PistaInicial;

    /// <summary>Continuar solo con la apariencia bien colocada o la firma invisible elegida.</summary>
    public bool PuedeContinuar =>
        _documento is not null
        && !NoAdmiteMasFirmas
        && (FirmarInvisible ? colocar.Invisible(_documento).Error is null : _colocacion is not null);

    /// <inheritdoc />
    public async Task AlLlegarAsync(object? parametro)
    {
        var pdf = PdfParaFirmar.Desde(parametro);
        _ruta = pdf.Ruta;
        _contrasenaPdf = pdf.ContrasenaPdf;
        NombreDelDocumento = Path.GetFileName(_ruta);
        await CargarAparienciaAsync().ConfigureAwait(true);

        // Abrir el PDF lee el archivo: fuera del hilo de la interfaz. La Mesa ya comprobó que se abre.
        var ruta = _ruta;
        var contrasena = _contrasenaPdf;
        var apertura = await Task.Run(() => abrir.Ejecutar(ruta, contrasena)).ConfigureAwait(true);
        // La Mesa ya comprobó que se abre; si el archivo cambió desde entonces, el fallo sube como antes.
        var documento = apertura.Documento ?? throw new PdfEngineException(apertura.Fallo ?? FalloPdf.Ilegible);
        _documento = documento;
        NoAdmiteMasFirmas = documento.DocMdp == NivelDocMdp.SinCambios;
        _paginas = [.. documento.Paginas.Select(p => p.Numero)];
        Miniaturas = !textos.MuestraMiniaturas ? [] : [.. documento.Paginas.Select(p =>
        {
            var (ancho, alto) = GeometriaPagina.De(p).Tamano;
            return new MiniaturaDePagina(p.Numero, ancho, alto);
        })];

        // Con el ajuste encendido y un PDF parecido al último firmado, la apariencia ya está donde la puso la última vez.
        var recordada = colocar.Recordada(documento, almacenDeAjustes.Cargar(rutas.CarpetaDeFirmados).RecordarColocacion);
        await MostrarPaginaAsync(recordada?.Pagina ?? (documento.Paginas.Count > 0 ? documento.Paginas[0].Numero : 1)).ConfigureAwait(true);
        if (recordada is not null)
        {
            ProponerColocacion(recordada);
        }

        if (documento.CamposDeFirma.Any(c => c.Firmado))
        {
            await AvisarDeFirmasAsync().ConfigureAwait(true);
        }

        if (textos.MuestraMiniaturas)
        {
            _ = CargarMiniaturasAsync();
        }

        Refrescar();
    }

    /// <inheritdoc />
    public void AlVolver()
    {
        // Se vuelve de "Cambiar apariencia" (o de Confirmar): la apariencia puede ser otra.
        _ = CargarAparienciaAsync();
        if (HayRecuadro)
        {
            Ajustar(RecuadroX, RecuadroY, RecuadroAncho, RecuadroAncho / _proporcion);
        }

        Refrescar();
    }

    /// <summary>
    /// Pone la apariencia en la colocación recordada, en la página visible. ColocarFirma ya comprobó que sirve en este
    /// documento; si el recuadro pisa una firma existente, Ajustar lo deja sin colocar y no se puede continuar.
    /// </summary>
    private void ProponerColocacion(Colocacion propuesta)
    {
        var pagina = _documento!.Paginas.First(p => p.Numero == propuesta.Pagina);
        var area = GeometriaPagina.De(pagina).AVista(propuesta.Rectangulo);
        _paginaDeLaFirma = propuesta.Pagina;
        Ajustar(area.X, area.Y, area.Ancho, area.Alto);
        _colocacionRecordada = _colocacion is not null;
    }

    // ----- Recuadro -----

    /// <summary>Un clic en la página: la apariencia aparece centrada en ese punto (en puntos de la página).</summary>
    public void ColocarEn(double x, double y)
    {
        if (!PuedeColocar)
        {
            return;
        }

        var ancho = Math.Min(AnchoInicial, AnchoDePagina * 0.8);
        var alto = ancho / _proporcion;
        _paginaDeLaFirma = PaginaVisible;
        _colocacionRecordada = false;
        Ajustar(x - (ancho / 2), y - (alto / 2), ancho, alto);
    }

    /// <summary>Con el teclado (Intro o Espacio en la hoja): la apariencia aparece en el centro de la página.</summary>
    public void ColocarEnElCentro() => ColocarEn(AnchoDePagina / 2, AltoDePagina / 2);

    /// <summary>Lleva la esquina de arriba a la izquierda del recuadro a ese punto (arrastrar).</summary>
    public void MoverA(double x, double y)
    {
        if (RecuadroVisible)
        {
            Ajustar(x, y, RecuadroAncho, RecuadroAlto);
        }
    }

    /// <summary>Mueve el recuadro (las flechas del teclado).</summary>
    public void Mover(double dx, double dy) => MoverA(RecuadroX + dx, RecuadroY + dy);

    /// <summary>
    /// Arrastra una esquina hasta ese punto; la opuesta queda fija y la apariencia conserva su proporción para que el
    /// PNG no se deforme.
    /// </summary>
    public void ArrastrarEsquina(EsquinaDelRecuadro esquina, double x, double y)
    {
        if (!RecuadroVisible)
        {
            return;
        }

        var izquierda = esquina is EsquinaDelRecuadro.ArribaIzquierda or EsquinaDelRecuadro.AbajoIzquierda;
        var arriba = esquina is EsquinaDelRecuadro.ArribaIzquierda or EsquinaDelRecuadro.ArribaDerecha;
        var fijoX = izquierda ? RecuadroX + RecuadroAncho : RecuadroX;
        var fijoY = arriba ? RecuadroY + RecuadroAlto : RecuadroY;
        var ancho = Math.Max(Math.Abs(fijoX - x), Math.Abs(fijoY - y) * _proporcion);

        // Hasta donde llega la página por el lado que se arrastra.
        var anchoLibre = izquierda ? fijoX : AnchoDePagina - fijoX;
        var altoLibre = arriba ? fijoY : AltoDePagina - fijoY;
        ancho = Math.Clamp(ancho, AnchoMinimo, Math.Max(AnchoMinimo, Math.Min(anchoLibre, altoLibre * _proporcion)));
        var alto = ancho / _proporcion;
        Ajustar(izquierda ? fijoX - ancho : fijoX, arriba ? fijoY - alto : fijoY, ancho, alto);
    }

    /// <summary>Agranda o achica el recuadro desde su esquina de arriba a la izquierda (teclado).</summary>
    public void CambiarTamano(double incrementoDeAncho)
    {
        if (RecuadroVisible)
        {
            var ancho = Math.Max(AnchoMinimo, RecuadroAncho + incrementoDeAncho);
            Ajustar(RecuadroX, RecuadroY, ancho, ancho / _proporcion);
        }
    }

    [RelayCommand]
    private void Quitar()
    {
        _paginaDeLaFirma = 0;
        _colocacionRecordada = false;
        _colocacion = null;
        EncimaDeOtraFirma = false;
        Refrescar();
    }

    /// <summary>Pone el recuadro dentro de la página, sin bajar del tamaño mínimo, y lo valida con ColocarFirma.</summary>
    private void Ajustar(double x, double y, double ancho, double alto)
    {
        var escala = Math.Min(1, Math.Min(AnchoDePagina / ancho, AltoDePagina / alto));
        ancho *= escala;
        alto *= escala;
        RecuadroAncho = ancho;
        RecuadroAlto = alto;
        RecuadroX = Math.Clamp(x, 0, AnchoDePagina - ancho);
        RecuadroY = Math.Clamp(y, 0, AltoDePagina - alto);

        var resultado = colocar.Ejecutar(_documento!, _paginaDeLaFirma, new AreaEnPagina(RecuadroX, RecuadroY, RecuadroAncho, RecuadroAlto));
        _colocacion = resultado.Colocacion;
        EncimaDeOtraFirma = resultado.Error == ErrorDeColocacion.EncimaDeOtraFirma;
        Refrescar();
    }

    // ----- Páginas -----

    [RelayCommand]
    private Task SeleccionarPaginaAsync(int numero) =>
        numero == PaginaVisible ? Task.CompletedTask : MostrarPaginaAsync(numero);

    /// <summary>"Página 3 de 4", entre los botones de anterior y siguiente (el teléfono no tiene miniaturas).</summary>
    public string PaginaDeTotal => Formato.Aplicar(Textos.MovilFirma_PaginaDeTotal, PaginaVisible, _paginas.Length);

    private bool HayPaginaAnterior => Array.IndexOf(_paginas, PaginaVisible) > 0;

    private bool HayPaginaSiguiente => Array.IndexOf(_paginas, PaginaVisible) is var i and >= 0 && i < _paginas.Length - 1;

    [RelayCommand(CanExecute = nameof(HayPaginaAnterior))]
    private Task PaginaAnteriorAsync() => MostrarPaginaAsync(_paginas[Array.IndexOf(_paginas, PaginaVisible) - 1]);

    [RelayCommand(CanExecute = nameof(HayPaginaSiguiente))]
    private Task PaginaSiguienteAsync() => MostrarPaginaAsync(_paginas[Array.IndexOf(_paginas, PaginaVisible) + 1]);

    [RelayCommand(CanExecute = nameof(HayPaginaAnterior))]
    private Task PrimeraPaginaAsync() => MostrarPaginaAsync(_paginas[0]);

    [RelayCommand(CanExecute = nameof(HayPaginaSiguiente))]
    private Task UltimaPaginaAsync() => MostrarPaginaAsync(_paginas[^1]);

    private async Task MostrarPaginaAsync(int numero)
    {
        var pagina = _documento!.Paginas.FirstOrDefault(p => p.Numero == numero);
        if (pagina is null)
        {
            return;
        }

        var geometria = GeometriaPagina.De(pagina);
        (AnchoDePagina, AltoDePagina) = geometria.Tamano;
        PaginaVisible = numero;
        OnPropertyChanged(nameof(PaginaDeTotal));
        PaginaAnteriorCommand.NotifyCanExecuteChanged();
        PaginaSiguienteCommand.NotifyCanExecuteChanged();
        PrimeraPaginaCommand.NotifyCanExecuteChanged();
        UltimaPaginaCommand.NotifyCanExecuteChanged();
        foreach (var m in Miniaturas)
        {
            m.Actual = m.Numero == numero;
        }

        FirmasExistentes = [.. _documento.CamposDeFirma
            .Where(c => c.Pagina == numero && c.Rectangulo is not null)
            .Select(c => geometria.AVista(c.Rectangulo!.Value))
            .Select(a => new FirmaExistenteEnPagina(a.X, a.Y, a.Ancho, a.Alto, Textos.Colocar_FirmaExistente))];
        Refrescar();

        ImagenDePagina = null;
        var imagen = await RenderizarAsync(numero, (int)Math.Round(AnchoDePagina * PixelesPorPunto)).ConfigureAwait(true);
        if (PaginaVisible == numero)
        {
            ImagenDePagina = imagen;
        }
    }

    private async Task CargarMiniaturasAsync()
    {
        foreach (var miniatura in Miniaturas)
        {
            miniatura.Imagen = await RenderizarAsync(miniatura.Numero, AnchoDeMiniatura).ConfigureAwait(true);
        }
    }

    /// <summary>El PNG de una página; si el visor no puede, la hoja se queda en blanco (el motor ya la abrió).</summary>
    private async Task<byte[]?> RenderizarAsync(int pagina, int ancho)
    {
        try
        {
            return await paginas.RenderizarPngAsync(_ruta, _contrasenaPdf, pagina, ancho).ConfigureAwait(true);
        }
#pragma warning disable CA1031 // El visor de cada plataforma puede fallar de muchas formas; la página se muestra en blanco.
        catch (Exception)
#pragma warning restore CA1031
        {
            return null;
        }
    }

    // ----- Firmas que ya tiene -----

    private async Task AvisarDeFirmasAsync()
    {
        var ruta = _ruta;
        var contrasena = _contrasenaPdf;
        var enLinea = almacenDeAjustes.Cargar(rutas.CarpetaDeFirmados).ComprobarEnLinea;
        var resultado = await Task.Run(() => verificar.Ejecutar(ruta, contrasena, enLinea)).ConfigureAwait(true);
        var firmas = resultado.Firmas;
        if (resultado.Error is not null || firmas.Count == 0)
        {
            return;
        }

        AvisoAntes = textos.AvisoAntes;
        if (firmas.Count == 1)
        {
            var firma = firmas[0];
            AvisoDestacado = firma.Estado switch
            {
                EstadoDeFirma.Valida => Textos.Colocar_AvisoUnaValida,
                EstadoDeFirma.NoComprobada => Textos.Colocar_AvisoUnaNoComprobada,
                EstadoDeFirma.DocumentoModificado => Textos.Colocar_AvisoUnaModificada,
                _ => Textos.Colocar_AvisoUnaNoValida,
            };
            AvisoDespues = firma.Firmante?.Titular is { Length: > 0 } titular
                ? Formato.Aplicar(textos.AvisoDe, titular)
                : textos.AvisoFin;
        }
        else
        {
            AvisoDestacado = VerificarViewModel.Resumir(firmas);
            AvisoDespues = textos.AvisoFin;
        }

        AvisoEstado = firmas.FirstOrDefault(f => f.Estado != EstadoDeFirma.Valida)?.Estado ?? EstadoDeFirma.Valida;
        HayAvisoDeFirmas = true;
    }

    /// <summary>"Ver firmas": el documento en Verificar; al volver, se sigue en Colocar.</summary>
    [RelayCommand]
    private Task VerFirmasAsync() => navegacion.NavigateTo<VerificarViewModel>(_ruta);

    // ----- Apariencia -----

    /// <summary>
    /// "Tu firma" y el recuadro muestran la apariencia dibujada ahora (igual que Confirmar al firmar), no el PNG
    /// guardado: un PNG de una versión anterior puede llevar datos que la apariencia ya no pide. Mientras se dibuja,
    /// o si el motor falla, se muestra el PNG guardado.
    /// </summary>
    private async Task CargarAparienciaAsync()
    {
        var version = ++_versionDeApariencia;
        var guardada = apariencias.Actual();
        AparienciaPng = guardada?.Png;
        _proporcion = ProporcionDe(AparienciaPng) ?? ProporcionPorDefecto;
        if (guardada is null)
        {
            return;
        }

        byte[] png;
        try
        {
            png = await renderizador.GenerarPngAsync(LineasDeApariencia.Solicitud(guardada, sesion.Datos?.Titular, reloj.Ahora))
                .ConfigureAwait(true);
        }
#pragma warning disable CA1031 // El motor de dibujo de cada plataforma puede fallar de muchas formas: se queda el PNG guardado, sin mensajes.
        catch (Exception)
#pragma warning restore CA1031
        {
            return;
        }

        if (version != _versionDeApariencia)
        {
            return;
        }

        AparienciaPng = png;
        _proporcion = ProporcionDe(png) ?? _proporcion;
        if (HayRecuadro)
        {
            Ajustar(RecuadroX, RecuadroY, RecuadroAncho, RecuadroAncho / _proporcion);
        }

        Refrescar();
    }

    /// <summary>Ancho / alto según la cabecera IHDR del PNG, o null si no se puede leer.</summary>
    private static double? ProporcionDe(byte[]? png)
    {
        if (png is not { Length: >= 24 })
        {
            return null;
        }

        var ancho = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
        var alto = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
        return ancho > 0 && alto > 0 ? (double)ancho / alto : null;
    }

    [RelayCommand]
    private Task CambiarAparienciaAsync() => navegacion.NavigateTo<CrearFirmaViewModel>();

    // ----- Salidas -----

    partial void OnFirmarInvisibleChanged(bool value) => Refrescar();

    partial void OnAparienciaPngChanged(byte[]? value) => OnPropertyChanged(nameof(HayApariencia));

    [RelayCommand(CanExecute = nameof(PuedeContinuar))]
    private Task ContinuarAsync() => navegacion.NavigateTo<ConfirmarViewModel>(new PdfParaFirmar(_ruta, _contrasenaPdf)
    {
        Colocacion = FirmarInvisible ? null : _colocacion,
    });

    [RelayCommand]
    private Task AtrasAsync() => navegacion.VolverAsync();

    [RelayCommand]
    private Task CancelarAsync() => navegacion.VolverALaMesaAsync();

    private void Refrescar()
    {
        OnPropertyChanged(nameof(HayRecuadro));
        OnPropertyChanged(nameof(RecuadroVisible));
        OnPropertyChanged(nameof(PuedeColocar));
        OnPropertyChanged(nameof(Pista));
        OnPropertyChanged(nameof(PuedeContinuar));
        ContinuarCommand.NotifyCanExecuteChanged();
    }
}
