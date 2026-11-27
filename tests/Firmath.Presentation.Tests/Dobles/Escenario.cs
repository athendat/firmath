// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Verificacion;
using Firmath.Pdf.IText;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Temas;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>
/// Costura S3: los ViewModels con el Core, la criptografía y el motor PDF reales; solo se simulan
/// la navegación y los servicios de plataforma. Los certificados son autofirmados y se generan aquí.
/// </summary>
internal sealed class Escenario : IDisposable
{
    private readonly ServiceProvider _proveedor;

    /// <param name="plataforma">Servicios de plataforma que sustituyen a los de escritorio (por ejemplo, Android).</param>
    /// <param name="primeraVez">Sin ninguna apariencia guardada; por defecto ya hay una, como tras la configuración inicial.</param>
    /// <param name="textosAceptados">Si los textos legales de esta versión ya se aceptaron (por defecto sí).</param>
    public Escenario(Func<Entorno, string>? carpetaDeFirmados = null, ICertificateStore? almacen = null, Action<IServiceCollection>? plataforma = null, bool primeraVez = false, bool textosAceptados = true)
    {
        Carpeta = carpetaDeFirmados?.Invoke(Entorno) ?? Entorno.Ruta("Firmados");
        Picker = new FilePickerSimulado();
        Dispatcher = new DispatcherSimulado();
        Lanzador = new LanzadorSimulado();
        Imagenes = new SelectorDeImagenesSimulado();
        Renderizador = new RenderizadorSimulado();
        Paginas = new RenderizadorDePaginasSimulado();
        Apariencias = new AparienciaEnMemoria();
        Reloj = new RelojSimulado();
        if (!primeraVez)
        {
            Apariencias.Guardada = AparienciaDeEjemplo();
        }
        AlmacenAjustes = new AlmacenDeAjustesSimulado();
        if (textosAceptados)
        {
            Aceptacion.Guardada = new AceptacionDeTextos(TextosLegales.Version, new DateTimeOffset(2026, 11, 1, 9, 0, 0, TimeSpan.FromHours(-5)));
        }
        Temas = new TemaSimulado();

        var servicios = new ServiceCollection().AddFirmath<ITextPdfEngine>();
        if (almacen is not null)
        {
            // El de la plataforma (aquí, uno de la prueba) reemplaza al de memoria de la composición.
            servicios.AddSingleton(almacen);
        }

        servicios
            .AddSingleton<IFilePicker>(Picker)
            .AddSingleton<IRecentDocumentsStore>(AlmacenDeRecientes)
            .AddSingleton<IDispatcher>(Dispatcher)
            .AddSingleton<ILanzadorDeArchivos>(Lanzador)
            .AddSingleton<ISelectorDeImagenes>(Imagenes)
            .AddSingleton<IAppearanceRenderer>(Renderizador)
            .AddSingleton<IPdfPageRenderer>(Paginas)
            .AddSingleton<IAparienciaStore>(Apariencias)
            .AddSingleton<IClock>(Reloj)
            .AddSingleton<IRevocationChecker>(Revocacion)
            .AddSingleton<IRutasDeUsuario>(new RutasSimuladas(Carpeta))
            .AddSingleton<ISettingsStore>(AlmacenAjustes)
            .AddSingleton<IThemeService>(Temas)
            .AddSingleton<IVersionDelProducto>(new VersionSimulada("2.4.7"))
            .AddSingleton<IAceptacionStore>(Aceptacion)
            .AddSingleton<IAbridorDeEnlaces>(Enlaces)
            .AddSingleton<INavigationService>(sp => new NavegacionSimulada(sp.GetRequiredService));
        plataforma?.Invoke(servicios);
        _proveedor = servicios.BuildServiceProvider();
        Navegacion = (NavegacionSimulada)_proveedor.GetRequiredService<INavigationService>();
    }

    public Entorno Entorno { get; } = new();

    public string Carpeta { get; }

    public FilePickerSimulado Picker { get; }

    public AlmacenDeRecientesEnMemoria AlmacenDeRecientes { get; } = new();

    public DispatcherSimulado Dispatcher { get; }

    public LanzadorSimulado Lanzador { get; }

    public SelectorDeImagenesSimulado Imagenes { get; }

    public RenderizadorSimulado Renderizador { get; }

    /// <summary>El visor de páginas de escritorio; sin él (como en Android) no hay Colocar.</summary>
    public RenderizadorDePaginasSimulado Paginas { get; }

    public AparienciaEnMemoria Apariencias { get; }

    public RelojSimulado Reloj { get; }

    /// <summary>La consulta de revocación al firmar: por defecto «no revocado», sin red.</summary>
    public EscenarioDeVerificacion.RevocacionSimulada Revocacion { get; } = new() { Estado = Firmath.Core.Verificacion.EstadoDeRevocacion.NoRevocado };
    public AlmacenDeAjustesSimulado AlmacenAjustes { get; }

    /// <summary>La aceptación de los textos legales; por defecto, la de esta versión.</summary>
    public AlmacenDeAceptacionEnMemoria Aceptacion { get; } = new();

    public AbridorDeEnlacesSimulado Enlaces { get; } = new();

    public TemaSimulado Temas { get; }

    public NavegacionSimulada Navegacion { get; }

    public static Apariencia AparienciaDeEjemplo() => new(
        TipoDeApariencia.Trazo, [[new(1, 2), new(30, 40)]], 480, 240, string.Empty, EstiloDeLetra.Caveat, null,
        OpcionesDeApariencia.PorDefecto, null, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]);

    public ICertificateStore Almacen => _proveedor.GetRequiredService<ICertificateStore>();

    public CertificadoEnSesion Sesion => _proveedor.GetRequiredService<CertificadoEnSesion>();

    public MesaViewModel Mesa => _proveedor.GetRequiredService<MesaViewModel>();

    public T Crear<T>()
        where T : notnull => _proveedor.GetRequiredService<T>();

    /// <summary>Un .p12 autofirmado de prueba en disco; devuelve su ruta.</summary>
    public string Certificado(string nombre = "maria.p12", string sujeto = "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset? hasta = null, string emisor = "CN=Autoridad de Certificación de Softel, O=Softel, C=CU")
    {
        var ruta = Entorno.Ruta(nombre);
        File.WriteAllBytes(ruta, CertificadosDePrueba.Pkcs12(sujeto: sujeto, hasta: hasta, emisor: emisor));
        return ruta;
    }

    /// <summary>Importa el certificado de prueba como lo hace el usuario y lo deja elegido en la sesión.</summary>
    public async Task ElegirCertificadoAsync(string? ruta = null)
    {
        var importar = Crear<Importar.ImportarCertificadoViewModel>();
        await importar.AbrirArchivoAsync(ruta ?? Certificado()).ConfigureAwait(true);
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null).ConfigureAwait(true);
        await importar.ContinuarCommand.ExecuteAsync(null).ConfigureAwait(true);
    }

    /// <summary>En Colocar, elige la firma invisible y continúa: el camino corto hasta Confirmar.</summary>
    public async Task<Confirmar.ConfirmarViewModel> SeguirSinFirmaVisibleAsync()
    {
        var colocar = Assert.IsType<Colocar.ColocarViewModel>(Navegacion.Visible);
        colocar.FirmarInvisible = true;
        await colocar.ContinuarCommand.ExecuteAsync(null).ConfigureAwait(true);
        return Assert.IsType<Confirmar.ConfirmarViewModel>(Navegacion.Visible);
    }

    public void Dispose()
    {
        _proveedor.Dispose();
        Entorno.Dispose();
    }
}
