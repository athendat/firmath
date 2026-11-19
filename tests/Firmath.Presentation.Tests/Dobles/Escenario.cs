using Firmath.Core;
using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;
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

    /// <param name="primeraVez">Sin ninguna apariencia guardada; por defecto ya hay una, como tras la configuración inicial.</param>
    public Escenario(Func<Entorno, string>? carpetaDeFirmados = null, ICertificateStore? almacen = null, bool primeraVez = false)
    {
        Carpeta = carpetaDeFirmados?.Invoke(Entorno) ?? Entorno.Ruta("Firmados");
        Picker = new FilePickerSimulado();
        Dispatcher = new DispatcherSimulado();
        Lanzador = new LanzadorSimulado();
        Imagenes = new SelectorDeImagenesSimulado();
        Renderizador = new RenderizadorSimulado();
        Apariencias = new AparienciaEnMemoria();
        Reloj = new RelojSimulado();
        if (!primeraVez)
        {
            Apariencias.Guardada = AparienciaDeEjemplo();
        }

        var servicios = new ServiceCollection().AddFirmath<MiPdfEngine>();
        if (almacen is not null)
        {
            // El de la plataforma (aquí, uno de la prueba) reemplaza al de memoria de la composición.
            servicios.AddSingleton(almacen);
        }

        _proveedor = servicios
            .AddSingleton<IFilePicker>(Picker)
            .AddSingleton<IDispatcher>(Dispatcher)
            .AddSingleton<ILanzadorDeArchivos>(Lanzador)
            .AddSingleton<ISelectorDeImagenes>(Imagenes)
            .AddSingleton<IAppearanceRenderer>(Renderizador)
            .AddSingleton<IAparienciaStore>(Apariencias)
            .AddSingleton<IClock>(Reloj)
            .AddSingleton<IRutasDeUsuario>(new RutasSimuladas(Carpeta))
            .AddSingleton<INavigationService>(sp => new NavegacionSimulada(sp.GetRequiredService))
            .BuildServiceProvider();
        Navegacion = (NavegacionSimulada)_proveedor.GetRequiredService<INavigationService>();
    }

    public Entorno Entorno { get; } = new();

    public string Carpeta { get; }

    public FilePickerSimulado Picker { get; }

    public DispatcherSimulado Dispatcher { get; }

    public LanzadorSimulado Lanzador { get; }

    public SelectorDeImagenesSimulado Imagenes { get; }

    public RenderizadorSimulado Renderizador { get; }

    public AparienciaEnMemoria Apariencias { get; }

    public RelojSimulado Reloj { get; }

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
    public string Certificado(string nombre = "maria.p12", string sujeto = "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset? hasta = null)
    {
        var ruta = Entorno.Ruta(nombre);
        File.WriteAllBytes(ruta, CertificadosDePrueba.Pkcs12(sujeto: sujeto, hasta: hasta));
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

    public void Dispose()
    {
        _proveedor.Dispose();
        Entorno.Dispose();
    }
}
