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
        Confiable = new PkiDePrueba("Confiable");
        Tsa = new TsaSimulada(Confiable.Tsa());
        // Un archivo de ajustes de una versión anterior, con «Comprobar certificados en línea» activado. Se lee con el
        // almacén de verdad, así que Verificar tiene que ignorar esa clave.
        var rutaAjustes = Entorno.Ruta("ajustes-de-version-anterior.json");
        Directory.CreateDirectory(Path.GetDirectoryName(rutaAjustes)!);
        File.WriteAllText(rutaAjustes, "{ \"CarpetaDeFirmados\": \"Firmados\", \"RecordarColocacion\": true, \"ComprobarEnLinea\": true }");
        _proveedor = new ServiceCollection()
            .AddFirmath<ITextPdfEngine>()
            .AddSingleton(new AnclasDeConfianza([Confiable.Raiz]))
            .AddSingleton<Firmath.Presentation.Ajustes.ISettingsStore>(new Firmath.Presentation.Ajustes.ArchivoDeAjustes(rutaAjustes))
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
    }

    public Entorno Entorno { get; } = new();

    public PkiDePrueba Confiable { get; }

    /// <summary>Una TSA local de la PKI de confianza: nunca se abre una conexión real.</summary>
    public TsaSimulada Tsa { get; }

    public FilePickerSimulado Picker { get; }

    /// <summary>El resolutor de URI de Android simulado (por defecto resuelve las rutas como en escritorio).</summary>
    public ResolutorDeUriSimulado Uris { get; } = new();

    public AlmacenDeRecientesEnMemoria AlmacenDeRecientes { get; } = new();

    /// <summary>Un servicio de la composición real (sin dobles), o null si no está registrado.</summary>
    public T? Servicio<T>() where T : class => _proveedor.GetService<T>();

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
