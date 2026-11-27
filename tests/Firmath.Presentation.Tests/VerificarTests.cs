// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Verificacion;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Presentation.Verificar;

namespace Firmath.Presentation.Tests;

/// <summary>S3: Verificar con Core, criptografía y motor reales y una PKI de prueba como ancla.</summary>
public sealed class VerificarTests : IDisposable
{
    private readonly EscenarioDeVerificacion _e = new();

    public void Dispose() => _e.Dispose();

    private async Task<VerificarViewModel> VerificarAsync(string ruta)
    {
        await _e.Navegacion.IniciarAsync();
        return await IrAVerificarAsync(ruta);
    }

    /// <summary>El enlace de la Mesa: elige el PDF y abre Verificar.</summary>
    private async Task<VerificarViewModel> IrAVerificarAsync(string ruta)
    {
        _e.Picker.Pdf = ruta;
        await _e.Mesa.VerificarCommand.ExecuteAsync(null);
        return Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Una_firma_valida_muestra_su_palabra_su_frase_sus_metadatos_y_el_resumen()
    {
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf"));

        Assert.Equal("Verificar firmas", vm.Titulo);
        Assert.Equal("Acta.pdf", vm.NombreDelArchivo);
        Assert.Equal("1 firma: 1 válida", vm.Resumen);
        Assert.Equal("Acta.pdf · 1 firma: 1 válida", vm.Subtitulo);
        Assert.True(vm.HayFirmas);
        Assert.False(vm.SinFirmas);
        var firma = Assert.Single(vm.Firmas);
        Assert.Equal(EstadoDeFirma.Valida, firma.Estado);
        Assert.Equal("Válida", firma.Palabra);
        Assert.Equal("Firma 1 de 1", firma.Numeracion);
        Assert.Matches(@"^Firma válida de Titular de prueba, el \d{1,2} de \p{L}+ de \d{4}\. El documento no ha cambiado\.$", firma.Frase);
        Assert.Matches(@"^Certificado de AC intermedia de prueba Confiable · comprobado en línea hoy, \d{2}:\d{2}$", firma.Metadatos);
        Assert.Equal("Detalles técnicos", firma.AlternarTexto);
        Assert.False(firma.DetallesVisibles);
    }

    [Fact]
    public async Task Los_cuatro_estados_y_el_resumen_de_tres_firmas()
    {
        using var desconocida = new Firmath.Pruebas.Comun.PkiDePrueba("Desconocida");
        var primera = _e.Firmar(_e.Confiable, "1.pdf", sujeto: "CN=Juan Ramos Gil, O=Softel, C=CU");
        var cambiada = _e.Cambiar(primera, "2.pdf");
        var segunda = _e.Firmar(desconocida, "3.pdf", cambiada, "CN=Ana Soto Leal, O=DATYS, C=CU");
        var tercera = _e.Firmar(_e.Confiable, "4.pdf", segunda, "CN=Luis Vera Cruz, O=Segurmática, C=CU");

        var vm = await VerificarAsync(tercera);

        Assert.Equal("3 firmas: 1 válida, 1 no comprobada, 1 con cambios", vm.Resumen);
        Assert.Equal("4.pdf · 3 firmas: 1 válida, 1 no comprobada, 1 con cambios", vm.Subtitulo);
        var (modificada, noComprobada, valida) = (vm.Firmas[0], vm.Firmas[1], vm.Firmas[2]);

        Assert.Equal("Documento modificado", modificada.Palabra);
        Assert.Equal("Firma 1 de 3", modificada.Numeracion);
        Assert.Equal("El documento cambió después de firmarse. Esta firma de Juan Ramos Gil ya no lo respalda.", modificada.Frase);
        Assert.Matches(@"^Certificado de AC intermedia de prueba Confiable · firmada el \d{1,2} de \p{L}+ de \d{4}$", modificada.Metadatos);
        Assert.True(modificada.EsRechazada);

        Assert.Equal("No comprobada", noComprobada.Palabra);
        Assert.Equal(
            "El certificado de Ana Soto Leal es de una autoridad que FIRMATH no reconoce, así que no podemos confirmar esta firma.",
            noComprobada.Frase);
        Assert.True(noComprobada.EsNoComprobada);
        Assert.False(noComprobada.PuedeComprobarDeNuevo);

        Assert.Equal("Válida", valida.Palabra);
        Assert.True(valida.EsValida);
    }

    [Fact]
    public async Task Comprobar_de_nuevo_consulta_la_revocacion_aunque_el_ajuste_este_apagado()
    {
        _e.AlmacenAjustes.Guardar(_e.AlmacenAjustes.Cargar(_e.Entorno.Ruta("Firmados")) with { ComprobarEnLinea = false });
        _e.Revocacion.Estado = EstadoDeRevocacion.NoComprobado;
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf", sujeto: "CN=Ana Soto Leal, O=DATYS, C=CU"));
        var firma = Assert.Single(vm.Firmas);
        Assert.Equal("No comprobada", firma.Palabra);

        // Con el ajuste apagado la verificación normal no sale a la red, pero el usuario pidió comprobar ahora.
        _e.Revocacion.Estado = EstadoDeRevocacion.NoRevocado;
        await firma.ComprobarDeNuevoCommand.ExecuteAsync(null);

        Assert.Equal("Válida", Assert.Single(vm.Firmas).Palabra);
    }

    [Fact]
    public async Task Sin_conexion_la_firma_es_No_comprobada_con_su_frase_y_Comprobar_de_nuevo_la_revalida()
    {
        _e.Revocacion.Estado = EstadoDeRevocacion.NoComprobado;
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf", sujeto: "CN=Ana Soto Leal, O=DATYS, C=CU"));
        var firma = Assert.Single(vm.Firmas);

        Assert.Equal("No comprobada", firma.Palabra);
        Assert.Equal("No pudimos comprobar si el certificado de Ana Soto Leal sigue activo. Conéctate para confirmarlo.", firma.Frase);
        Assert.Equal("1 firma: 1 no comprobada", vm.Resumen);
        Assert.True(firma.PuedeComprobarDeNuevo);
        Assert.Equal("Comprobar de nuevo", firma.ComprobarDeNuevoTexto);

        _e.Revocacion.Estado = EstadoDeRevocacion.NoRevocado;
        await firma.ComprobarDeNuevoCommand.ExecuteAsync(null);

        Assert.Equal("1 firma: 1 válida", vm.Resumen);
        Assert.Equal("Válida", Assert.Single(vm.Firmas).Palabra);
    }

    [Theory]
    [InlineData(Firmath.Pruebas.Comun.TipoClave.Rsa2048, "RSA 2048 · SHA-256")]
    [InlineData(Firmath.Pruebas.Comun.TipoClave.P256, "ECDSA P-256 · SHA-256")]
    [InlineData(Firmath.Pruebas.Comun.TipoClave.P384, "ECDSA P-384 · SHA-384")]
    [InlineData(Firmath.Pruebas.Comun.TipoClave.P521, "ECDSA P-521 · SHA-512")]
    public async Task Los_detalles_tecnicos_muestran_el_tamano_de_la_clave_RSA_o_la_curva_EC(Firmath.Pruebas.Comun.TipoClave clave, string esperado)
    {
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf", clave: clave));

        var algoritmo = Assert.Single(Assert.Single(vm.Firmas).Detalles, d => d.Etiqueta == "Algoritmo");
        Assert.Equal(esperado, algoritmo.Valor);
    }

    [Fact]
    public async Task Una_firma_con_sello_de_tiempo_muestra_B_T_y_la_hora_garantizada_en_los_detalles()
    {
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf", conSello: true));

        var detalles = Assert.Single(vm.Firmas).Detalles;
        Assert.Equal("PAdES B-T", Assert.Single(detalles, d => d.Etiqueta == "Formato").Valor);
        Assert.Matches(@"^\d{2}/\d{2}/\d{4}, \d{2}:\d{2} · con sello de tiempo$", Assert.Single(detalles, d => d.Etiqueta == "Hora").Valor);
    }

    /// <summary>La consulta de revocación (OCSP/CRL) puede tardar 10 s: no debe tener ocupada la interfaz.</summary>
    [Fact]
    public async Task Comprobar_de_nuevo_consulta_la_revocacion_fuera_del_hilo_de_la_interfaz()
    {
        _e.Revocacion.Estado = EstadoDeRevocacion.NoComprobado;
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf"));
        var firma = Assert.Single(vm.Firmas);
        _e.Revocacion.Estado = EstadoDeRevocacion.NoRevocado;
        _e.Revocacion.Entro.Reset();
        _e.Revocacion.Pausa = new ManualResetEventSlim();

        var comprobando = firma.ComprobarDeNuevoCommand.ExecuteAsync(null);

        // Si la consulta corriera en este hilo, el comando no habría vuelto hasta terminar.
        Assert.True(_e.Revocacion.Entro.Wait(TimeSpan.FromSeconds(10)));
        Assert.False(comprobando.IsCompleted);
        Assert.True(vm.Verificando);
        _e.Revocacion.Pausa.Set();
        await comprobando;
        Assert.False(vm.Verificando);
        Assert.Equal("1 firma: 1 válida", vm.Resumen);
    }

    [Fact]
    public async Task Un_certificado_revocado_es_No_valida_con_su_frase()
    {
        _e.Revocacion.Estado = EstadoDeRevocacion.Revocado;

        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf", sujeto: "CN=Ana Soto Leal, O=DATYS, C=CU"));

        var firma = Assert.Single(vm.Firmas);
        Assert.Equal("No válida", firma.Palabra);
        Assert.Equal("El certificado de Ana Soto Leal fue revocado por su autoridad de certificación. Esta firma no es válida.", firma.Frase);
        Assert.Equal("1 firma: 1 no válida", vm.Resumen);
        Assert.True(firma.EsRechazada);
    }

    [Fact]
    public async Task Los_detalles_tecnicos_se_muestran_y_se_ocultan()
    {
        var vm = await VerificarAsync(_e.Firmar(_e.Confiable, "Acta.pdf"));
        var firma = Assert.Single(vm.Firmas);

        firma.AlternarDetallesCommand.Execute(null);

        Assert.True(firma.DetallesVisibles);
        Assert.Equal("Ocultar detalles técnicos", firma.AlternarTexto);
        Assert.Collection(
            firma.Detalles,
            d => Assert.Equal(("Formato", "PAdES B-B"), (d.Etiqueta, d.Valor)),
            d => Assert.Equal(("Algoritmo", "RSA 2048 · SHA-256"), (d.Etiqueta, d.Valor)),
            d =>
            {
                Assert.Equal("Hash del documento", d.Etiqueta);
                Assert.Matches(@"^SHA-256 · [0-9a-f]{4}…[0-9a-f]{4}$", d.Valor);
            },
            d => Assert.Equal(("Autoridad de certificación", "AC intermedia de prueba Confiable"), (d.Etiqueta, d.Valor)),
            d =>
            {
                Assert.Equal("Número de serie", d.Etiqueta);
                Assert.False(string.IsNullOrWhiteSpace(d.Valor));
            },
            d => Assert.Equal(("Hora", "Reloj del equipo del firmante (sin sello de tiempo)"), (d.Etiqueta, d.Valor)));

        firma.AlternarDetallesCommand.Execute(null);

        Assert.False(firma.DetallesVisibles);
        Assert.Equal("Detalles técnicos", firma.AlternarTexto);
    }

    [Fact]
    public async Task Un_pdf_sin_firmas_lo_dice_y_ofrece_firmarlo()
    {
        var pdf = _e.Entorno.Pdf("Libre.pdf");
        await _e.Navegacion.IniciarAsync();
        var vm = await IrAVerificarAsync(pdf);

        Assert.True(vm.SinFirmas);
        Assert.False(vm.HayFirmas);
        Assert.Equal("sin firmas", vm.Resumen);
        Assert.Equal("Este PDF no tiene firmas digitales", vm.SinFirmasTitulo);
        Assert.Equal("Puede tener firmas pegadas como imagen, pero esas no se pueden comprobar. ¿Quieres firmarlo tú?", vm.SinFirmasAyuda);
        Assert.Equal("Firmar este documento", vm.FirmarEsteTexto);

        await vm.FirmarEsteCommand.ExecuteAsync(null);

        // Sin certificado en la sesión, firmar pasa primero por Importar, como al abrir el PDF en la Mesa.
        Assert.IsType<Firmath.Presentation.Importar.ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Volver_a_Firmar_regresa_a_la_Mesa_y_Abrir_otro_PDF_verifica_el_elegido()
    {
        var vm = await VerificarAsync(_e.Entorno.Pdf("Libre.pdf"));
        Assert.Equal("Abrir otro PDF", vm.AbrirOtroTexto);
        Assert.Equal("Volver a Firmar", vm.VolverTexto);

        _e.Picker.Pdf = _e.Firmar(_e.Confiable, "Firmado.pdf");
        await vm.AbrirOtroCommand.ExecuteAsync(null);

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.Equal("Firmado.pdf · 1 firma: 1 válida", vm.Subtitulo);
        Assert.True(vm.HayFirmas);

        await vm.VolverCommand.ExecuteAsync(null);

        Assert.Equal([typeof(Firmath.Presentation.Mesa.MesaViewModel)], _e.Navegacion.Pila);
    }

    [Fact]
    public async Task Un_pdf_danado_muestra_el_error_en_la_pantalla_con_su_salida()
    {
        var ruta = _e.Entorno.Ruta("Roto.pdf");
        File.WriteAllText(ruta, "esto no es un PDF");

        var vm = await VerificarAsync(ruta);

        Assert.True(vm.HayError);
        Assert.Equal("PDF dañado", vm.ErrorPalabra);
        Assert.Equal(Firmath.Presentation.Confirmar.GravedadDeError.Error, vm.ErrorGravedad);
        Assert.Equal("Elegir otro PDF", vm.ErrorSalida);
        Assert.False(vm.HayFirmas);
        Assert.False(vm.SinFirmas);
    }

    [Fact]
    public async Task Un_pdf_con_contrasena_la_pide_y_verifica_al_escribirla()
    {
        var protegido = _e.Entorno.Ruta("Protegido.pdf");
        Firmath.Pruebas.Comun.Fixtures.Cifrar(_e.Firmar(_e.Confiable, "Base.pdf"), protegido, Firmath.Pruebas.Comun.AlgoritmoDeCifrado.Aes256);

        var vm = await VerificarAsync(protegido);

        Assert.Equal("PDF protegido", vm.ErrorPalabra);
        Assert.Equal(Firmath.Presentation.Confirmar.GravedadDeError.Aviso, vm.ErrorGravedad);
        Assert.Equal("Escribir contraseña del PDF", vm.ErrorSalida);

        await vm.SalidaCommand.ExecuteAsync(null);
        Assert.True(vm.PideContrasenaPdf);
        Assert.False(vm.HayError);

        vm.ContrasenaPdf = "equivocada";
        await vm.ComprobarConContrasenaCommand.ExecuteAsync(null);
        Assert.Equal("Contraseña incorrecta", vm.ErrorPalabra);

        await vm.SalidaCommand.ExecuteAsync(null);
        vm.ContrasenaPdf = Firmath.Pruebas.Comun.Fixtures.ContrasenaDeUsuario;
        await vm.ComprobarConContrasenaCommand.ExecuteAsync(null);

        Assert.False(vm.HayError);
        Assert.False(vm.PideContrasenaPdf);
        Assert.Single(vm.Firmas);
    }
}
