// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Movil;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>S3: Mis certificados y «Recordar» con los textos del diseño móvil (almacén seguro del teléfono).</summary>
public sealed class MisCertificadosEnElTelefonoTests : IDisposable
{
    private readonly Escenario _e = new(plataforma: s => s.AddSingleton<ITextosDeCertificados, TextosDeCertificadosMovil>());

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Mis_certificados_habla_del_almacen_seguro_del_telefono()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.NavigateTo<CertificadosViewModel>();
        var vm = Assert.IsType<CertificadosViewModel>(_e.Navegacion.Visible);

        Assert.Equal("Mis certificados", vm.Titulo);
        Assert.Equal("Guardados cifrados en el almacén seguro del teléfono. Las contraseñas nunca se guardan.", vm.Indicacion);
        Assert.Equal("Añadir", vm.AnadirTexto);
        Assert.Equal("Usar por defecto", vm.UsarPorDefectoTexto);
        Assert.Equal("Quitar", vm.QuitarTexto);
    }

    [Fact]
    public void La_casilla_de_Importar_dice_telefono_y_explica_donde_se_guarda()
    {
        var importar = _e.Crear<ImportarCertificadoViewModel>();

        Assert.Equal("Recordar este certificado en este teléfono", importar.RecordarTexto);
        Assert.Equal("Se guarda cifrado en el almacén seguro del teléfono. La contraseña nunca se guarda.", importar.RecordarAyuda);
        Assert.True(importar.Recordar);
    }

    [Fact]
    public async Task Si_el_almacen_del_telefono_falla_el_error_sale_en_la_pantalla_con_el_texto_del_telefono()
    {
        using var roto = new Escenario(almacen: new AlmacenQueFalla(), plataforma: s => s.AddSingleton<ITextosDeCertificados, TextosDeCertificadosMovil>());
        var importar = roto.Crear<ImportarCertificadoViewModel>();
        await importar.AbrirArchivoAsync(roto.Certificado());
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);

        await importar.ContinuarCommand.ExecuteAsync(null);

        Assert.True(importar.HayErrorDelArchivo);
        Assert.Equal(
            "No pudimos guardar el certificado en este teléfono. Desmarca «Recordar este certificado en este teléfono» para seguir sin guardarlo.",
            importar.ErrorDelArchivo);
    }

    [Fact]
    public void Los_textos_de_escritorio_siguen_igual_si_la_plataforma_no_registra_los_suyos()
    {
        using var escritorio = new Escenario();
        var importar = escritorio.Crear<ImportarCertificadoViewModel>();

        Assert.Equal("Recordar este certificado en este equipo", importar.RecordarTexto);
    }

    private sealed class AlmacenQueFalla : ICertificateStore
    {
        public IReadOnlyList<CertificadoGuardado> Listar() => [];

        public void Guardar(CertificadoGuardado certificado) => throw new IOException("sin espacio");

        public void Quitar(string huella) => throw new IOException("sin espacio");
    }
}
