using Firmath.Core.Certificados;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 (ticket 06): la tarjeta del certificado predeterminado al pie de la barra lateral. Sus tres estados (vigente, vence
/// pronto, sin certificado), pulsarla y que se actualice al cambiar el predeterminado. Parte de las pruebas de la etiqueta de la Mesa.
/// </summary>
public sealed class TarjetaDelCertificadoTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task ImportarAsync(string nombre, string sujeto, DateTimeOffset? hasta = null)
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();
        var ruta = _e.Certificado(nombre, sujeto, hasta);
        await importar.AbrirArchivoAsync(ruta);
        importar.Contrasena = Firmath.Pruebas.Comun.CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        importar.Recordar = true;
        await importar.ContinuarCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Con_un_certificado_vigente_la_tarjeta_muestra_titular_y_vigente_hasta_y_no_avisa()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));

        Assert.True(tarjeta.HayCertificado);
        Assert.Equal("María Pérez Díaz", tarjeta.Titular);
        Assert.Equal("Vigente hasta mar. 2028", tarjeta.Linea);
        Assert.False(tarjeta.VencePronto);
        Assert.Equal("Vigente", tarjeta.Palabra);
    }

    [Fact]
    public async Task Con_30_dias_o_menos_la_tarjeta_avisa_con_la_palabra_y_el_icono_de_aviso()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(29));

        Assert.True(tarjeta.HayCertificado);
        Assert.Equal("María Pérez Díaz", tarjeta.Titular);
        Assert.True(tarjeta.VencePronto);
        Assert.Equal("Vence pronto", tarjeta.Palabra);
        Assert.StartsWith("Vence pronto · hasta ", tarjeta.Linea);
    }

    [Fact]
    public async Task Sin_certificado_predeterminado_la_tarjeta_invita_a_importar_y_pulsarla_lleva_a_Importar()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();

        Assert.False(tarjeta.HayCertificado);
        Assert.Equal("Sin certificado predeterminado", tarjeta.Titular);
        Assert.Equal("Importa un certificado para firmar.", tarjeta.Linea);

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Pulsar_la_tarjeta_con_certificado_lleva_a_Mis_certificados_con_la_barra_marcada()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", DateTimeOffset.UtcNow.AddDays(200));

        await tarjeta.AbrirCommand.ExecuteAsync(null);

        Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);
        Assert.Equal(DestinoPrincipal.MisCertificados, _e.Navegacion.DestinoActual);
    }

    [Fact]
    public async Task La_tarjeta_se_actualiza_cuando_cambia_el_predeterminado()
    {
        await _e.Navegacion.IniciarAsync();
        var tarjeta = _e.Crear<TarjetaDelCertificado>();
        await ImportarAsync("maria.p12", "CN=María Pérez Díaz, O=Softel, C=CU", new DateTimeOffset(2028, 3, 14, 12, 0, 0, TimeSpan.Zero));
        await ImportarAsync("ana.p12", "CN=Ana Gómez Ruiz, O=Softel, C=CU", new DateTimeOffset(2029, 1, 10, 12, 0, 0, TimeSpan.Zero));
        Assert.Equal("María Pérez Díaz", tarjeta.Titular);

        var ana = _e.Almacen.Listar().Single(g => g.Datos.Titular == "Ana Gómez Ruiz");
        _e.Crear<GestionarCertificados>().MarcarPredeterminado(ana.Datos.Huella);

        Assert.Equal("Ana Gómez Ruiz", tarjeta.Titular);
        Assert.Equal("Vigente hasta ene. 2029", tarjeta.Linea);
    }
}
