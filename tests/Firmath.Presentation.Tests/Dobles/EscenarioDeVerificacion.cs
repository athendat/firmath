using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Firma;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Certificados;
using Firmath.Pdf.MiPdf;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Servicios;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>
/// Costura S3 para Verificar: ViewModels, Core, criptografía y motor reales. Las anclas son las de una PKI de prueba
/// generada aquí (en lugar de las cubanas) y solo se simulan la revocación y los servicios de plataforma.
/// </summary>
internal sealed class EscenarioDeVerificacion : IDisposable
{
    private readonly ServiceProvider _proveedor;

    public EscenarioDeVerificacion()
    {
        Picker = new FilePickerSimulado();
        Revocacion = new RevocacionSimulada { Estado = EstadoDeRevocacion.NoRevocado };
        Confiable = new PkiDePrueba("Confiable");
        _proveedor = new ServiceCollection()
            .AddFirmath<MiPdfEngine>()
            .AddSingleton(new AnclasDeConfianza([Confiable.Raiz]))
            .AddSingleton<IRevocationChecker>(Revocacion)
            .AddSingleton<IFilePicker>(Picker)
            .AddSingleton<IRecentDocumentsStore>(AlmacenDeRecientes)
            .AddSingleton<IDispatcher>(new DispatcherSimulado())
            .AddSingleton<ILanzadorDeArchivos>(new LanzadorSimulado())
            .AddSingleton<Firmath.Core.Firma.IAparienciaStore>(new AparienciaEnMemoria { Guardada = Escenario.AparienciaDeEjemplo() })
            .AddSingleton<Firmath.Presentation.Servicios.IAppearanceRenderer, RenderizadorSimulado>()
            .AddSingleton<Firmath.Presentation.Servicios.ISelectorDeImagenes, SelectorDeImagenesSimulado>()
            .AddSingleton<IRutasDeUsuario>(new RutasSimuladas(Entorno.Ruta("Firmados")))
            .AddSingleton<INavigationService>(sp => new NavegacionSimulada(sp.GetRequiredService))
            .BuildServiceProvider();
        Navegacion = (NavegacionSimulada)_proveedor.GetRequiredService<INavigationService>();
    }

    public Entorno Entorno { get; } = new();

    public PkiDePrueba Confiable { get; }

    public FilePickerSimulado Picker { get; }

    public AlmacenDeRecientesEnMemoria AlmacenDeRecientes { get; } = new();

    public RevocacionSimulada Revocacion { get; }

    public NavegacionSimulada Navegacion { get; }

    public Firmath.Presentation.Mesa.MesaViewModel Mesa => Crear<Firmath.Presentation.Mesa.MesaViewModel>();

    public T Crear<T>()
        where T : notnull => _proveedor.GetRequiredService<T>();

    /// <summary>Firma <paramref name="origen"/> (o un PDF nuevo) con una hoja de <paramref name="pki"/> y devuelve el firmado.</summary>
    public string Firmar(PkiDePrueba pki, string nombre, string? origen = null, string sujeto = "CN=Titular de prueba, O=Pruebas FIRMATH, C=CU")
    {
        var lectura = new LectorPkcs12().Leer(pki.Hoja(sujeto: sujeto), CertificadosDePrueba.Contrasena);
        using var certificado = lectura.Certificado!;
        var destino = Entorno.Ruta(nombre);
        var resultado = Crear<FirmarDocumento>().Ejecutar(new SolicitudDeFirma(origen ?? Entorno.Pdf(), destino, certificado));
        Assert.Null(resultado.Error);
        return destino;
    }

    /// <summary>Añade una revisión que cambia el contenido de una página.</summary>
    public string Cambiar(string origen, string nombre)
    {
        var destino = Entorno.Ruta(nombre);
        Fixtures.CambiarContenidoDePagina(origen, destino);
        return destino;
    }

    public void Dispose()
    {
        _proveedor.Dispose();
        Confiable.Dispose();
        Entorno.Dispose();
    }

    internal sealed class RevocacionSimulada : IRevocationChecker
    {
        public EstadoDeRevocacion Estado { get; set; }

        public EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida) =>
            permitida ? Estado : EstadoDeRevocacion.NoComprobado;
    }
}
