// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Certificados;
using Firmath.Pdf.IText;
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
        Tsa = new TsaSimulada(Confiable.Tsa());
        _proveedor = new ServiceCollection()
            .AddFirmath<ITextPdfEngine>()
            .AddSingleton(new AnclasDeConfianza([Confiable.Raiz]))
            .AddSingleton<IRevocationChecker>(Revocacion)
            .AddSingleton<Firmath.Presentation.Ajustes.ISettingsStore>(AlmacenAjustes)
            .AddSingleton<ITimestampClient>(Tsa)
            .AddSingleton<IFilePicker>(Picker)
            .AddSingleton<IResolutorDeDocumentos>(Uris)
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
        AlmacenAjustes.Guardar(AlmacenAjustes.Cargar(Entorno.Ruta("Firmados")) with { ComprobarEnLinea = true });
    }

    public Entorno Entorno { get; } = new();

    public PkiDePrueba Confiable { get; }

    /// <summary>Una TSA local de la PKI de confianza: nunca se abre una conexión real.</summary>
    public TsaSimulada Tsa { get; }

    public FilePickerSimulado Picker { get; }

    /// <summary>El resolutor de URI de Android simulado (por defecto resuelve las rutas como en escritorio).</summary>
    public ResolutorDeUriSimulado Uris { get; } = new();

    public AlmacenDeRecientesEnMemoria AlmacenDeRecientes { get; } = new();

    /// <summary>Los ajustes de la prueba: parte con «Comprobar certificados en línea» encendido, para que cada prueba lo diga si cambia.</summary>
    public AlmacenDeAjustesSimulado AlmacenAjustes { get; } = new();

    public RevocacionSimulada Revocacion { get; }

    public NavegacionSimulada Navegacion { get; }

    public Firmath.Presentation.Mesa.MesaViewModel Mesa => Crear<Firmath.Presentation.Mesa.MesaViewModel>();

    public T Crear<T>()
        where T : notnull => _proveedor.GetRequiredService<T>();

    /// <summary>Firma <paramref name="origen"/> (o un PDF nuevo) con una hoja de <paramref name="pki"/> y devuelve el firmado.</summary>
    public string Firmar(
        PkiDePrueba pki, string nombre, string? origen = null, string sujeto = "CN=Titular de prueba, O=Pruebas FIRMATH, C=CU",
        TipoClave clave = TipoClave.Rsa2048, bool conSello = false)
    {
        var lectura = new LectorPkcs12().Leer(pki.Hoja(clave, sujeto), CertificadosDePrueba.Contrasena);
        using var certificado = lectura.Certificado!;
        var destino = Entorno.Ruta(nombre);
        var resultado = Crear<FirmarDocumento>().Ejecutar(new SolicitudDeFirma(origen ?? Entorno.Pdf(), destino, certificado)
        {
            AnadirSelloDeTiempo = conSello,
            DireccionDelSello = conSello ? "https://tsa.ejemplo.test/tsr" : null,
        });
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

        /// <summary>Cuántas veces se consultó la revocación.</summary>
        public int Consultas { get; private set; }

        /// <summary>Si no es null, la consulta espera a que se libere antes de responder (como una red lenta).</summary>
        public ManualResetEventSlim? Pausa { get; set; }

        /// <summary>Se activa cuando una consulta empieza.</summary>
        public ManualResetEventSlim Entro { get; } = new();

        public EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida)
        {
            Consultas++;
            Entro.Set();
            // El tiempo de espera evita colgar la prueba si el comando bloqueara el hilo que debe liberarla.
            Pausa?.Wait(TimeSpan.FromSeconds(10));
            return permitida ? Estado : EstadoDeRevocacion.NoComprobado;
        }
    }

    /// <summary>Una TSA local de BouncyCastle detrás de <see cref="ITimestampClient"/>.</summary>
    internal sealed class TsaSimulada(TsaDePrueba local) : ITimestampClient
    {
        public byte[] Sellar(Uri direccion, byte[] huella, AlgoritmoHash hash) => local.Sellar(huella, hash switch
        {
            AlgoritmoHash.Sha384 => HashAlgorithmName.SHA384,
            AlgoritmoHash.Sha512 => HashAlgorithmName.SHA512,
            _ => HashAlgorithmName.SHA256,
        });
    }
}
