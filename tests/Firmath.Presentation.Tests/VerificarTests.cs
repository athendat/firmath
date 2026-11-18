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
        Assert.Matches(@"^Certificado de Pruebas FIRMATH · comprobado en línea hoy, \d{2}:\d{2}$", firma.Metadatos);
        Assert.Equal("Detalles técnicos", firma.AlternarTexto);
        Assert.False(firma.DetallesVisibles);
    }
}
