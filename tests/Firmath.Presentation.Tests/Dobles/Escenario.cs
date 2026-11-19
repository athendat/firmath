using Firmath.Core.Certificados;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Certificados;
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
    public Escenario(Func<Entorno, string>? carpetaDeFirmados = null, ICertificateStore? almacen = null, Action<IServiceCollection>? plataforma = null)
    {
        Carpeta = carpetaDeFirmados?.Invoke(Entorno) ?? Entorno.Ruta("Firmados");
        Picker = new FilePickerSimulado();
        Dispatcher = new DispatcherSimulado();
        Lanzador = new LanzadorSimulado();
        AlmacenAjustes = new AlmacenDeAjustesSimulado();
        Temas = new TemaSimulado();

        var servicios = new ServiceCollection().AddFirmath<MiPdfEngine>();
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
            .AddSingleton<IRutasDeUsuario>(new RutasSimuladas(Carpeta))
            .AddSingleton<ISettingsStore>(AlmacenAjustes)
            .AddSingleton<IThemeService>(Temas)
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

    public AlmacenDeAjustesSimulado AlmacenAjustes { get; }

    public TemaSimulado Temas { get; }

    public NavegacionSimulada Navegacion { get; }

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
