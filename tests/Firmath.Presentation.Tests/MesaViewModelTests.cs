// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Pruebas.Comun;

namespace Firmath.Presentation.Tests;

public sealed class MesaViewModelTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public void La_Mesa_vacia_muestra_los_textos_del_diseno()
    {
        var mesa = _e.Mesa;

        Assert.Equal("Firmar un documento", mesa.Titulo);
        Assert.Equal("Abre el PDF, coloca tu firma y fírmalo. Tres pasos.", mesa.Indicacion);
        Assert.Equal(
            "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva.",
            mesa.SinRecientes);
        Assert.Equal("Arrastra aquí el PDF que quieres firmar", mesa.ZonaTitulo);
        Assert.Equal("elige un archivo", mesa.ZonaElegir);
        Assert.Equal("Suéltalo para abrirlo", mesa.ZonaSoltar);
    }

    [Fact]
    public async Task Elegir_un_PDF_sin_certificado_pasa_por_Importar_y_sigue_con_ese_PDF()
    {
        await _e.Navegacion.IniciarAsync();
        _e.Picker.Pdf = _e.Entorno.Pdf();

        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);

        var importar = Assert.IsType<ImportarCertificadoViewModel>(_e.Navegacion.Visible);
        _e.Picker.Certificado = _e.Certificado();
        await importar.ElegirArchivoCommand.ExecuteAsync(null);
        importar.Contrasena = CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Elegir_un_PDF_con_el_certificado_ya_abierto_va_directo_a_Colocar()
    {
        await _e.Navegacion.IniciarAsync();
        _e.Sesion.Elegir([1], DatosDe("María"));
        _e.Picker.Pdf = _e.Entorno.Pdf("Contrato.pdf");

        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);

        var colocar = Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Contrato.pdf", colocar.NombreDelDocumento);
    }

    [Fact]
    public async Task Cancelar_el_selector_deja_la_Mesa_como_estaba()
    {
        await _e.Navegacion.IniciarAsync();
        _e.Picker.Pdf = null;

        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
    }

    [Fact]
    public async Task Soltar_un_PDF_en_la_zona_lo_abre_y_apaga_el_estado_de_arrastre()
    {
        await _e.Navegacion.IniciarAsync();
        _e.Sesion.Elegir([1], DatosDe("María"));
        _e.Mesa.Arrastrando = true;

        await _e.Mesa.AbrirPdfAsync(_e.Entorno.Pdf());

        Assert.False(_e.Mesa.Arrastrando);
        Assert.IsType<Colocar.ColocarViewModel>(_e.Navegacion.Visible);
    }

    internal static Core.Certificados.DatosDelCertificado DatosDe(string titular) =>
        new(titular, "Softel", Core.Certificados.TipoDeTitular.PersonaNatural, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddYears(1), "AA", "01");
}
