using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Tests.Dobles;

namespace Firmath.Presentation.Tests;

/// <summary>S3 de Colocar (paso 2): Core y motor reales, con el visor de páginas simulado.</summary>
public sealed class ColocarTests : IDisposable
{
    private readonly Escenario _e = new();

    public void Dispose() => _e.Dispose();

    private async Task<ColocarViewModel> LlegarAColocarAsync(string? pdf = null)
    {
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();
        _e.Picker.Pdf = pdf ?? _e.Entorno.Pdf("Contrato.pdf", paginas: 3);
        await _e.Mesa.ElegirPdfCommand.ExecuteAsync(null);
        return Assert.IsType<ColocarViewModel>(_e.Navegacion.Visible);
    }

    [Fact]
    public async Task Al_abrir_un_PDF_se_llega_a_Colocar_con_los_textos_del_diseno_y_Continuar_desactivado()
    {
        var vm = await LlegarAColocarAsync();

        Assert.Equal([typeof(MesaViewModel), typeof(ColocarViewModel)], _e.Navegacion.Pila);
        Assert.Equal("Contrato.pdf", vm.NombreDelDocumento);
        Assert.Equal("Paso 2 de 3", vm.Etapa);
        Assert.Equal("Pasos", vm.PasosAccesible);
        Assert.Equal("Abrir", vm.PasoAbrir);
        Assert.Equal("Colocar", vm.PasoColocar);
        Assert.Equal("Firmar", vm.PasoFirmar);
        Assert.Equal("Cancelar", vm.CancelarTexto);
        Assert.Equal("Páginas", vm.PaginasAccesible);
        Assert.Equal("Haz clic donde quieres que aparezca tu firma", vm.Pista);
        Assert.Equal("Tu firma", vm.TuFirmaTitulo);
        Assert.Equal("Cambiar apariencia", vm.CambiarAparienciaTexto);
        Assert.Equal("Firmar sin que se vea la firma en la página", vm.InvisibleTexto);
        Assert.Equal("La firma con tu certificado se añade igual.", vm.InvisibleAyuda);
        Assert.Equal("Arrástrala o muévela con las flechas. Usa las esquinas para cambiar su tamaño.", vm.AyudaMover);
        Assert.Equal("No se puede colocar encima de una firma existente.", vm.AyudaEncima);
        Assert.Equal("Continuar", vm.ContinuarTexto);
        Assert.Equal("Atrás", vm.AtrasTexto);
        Assert.False(vm.PuedeContinuar);
        Assert.False(vm.ContinuarCommand.CanExecute(null));
    }
}
