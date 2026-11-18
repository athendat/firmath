using Firmath.Presentation.Confirmar;
using Firmath.Presentation.Recientes;
using Firmath.Presentation.Tests.Dobles;
using Firmath.Presentation.Verificar;

namespace Firmath.Presentation.Tests;

/// <summary>S3: tocar un firmado reciente lleva a Verificar; si el archivo ya no existe, Verificar lo explica.</summary>
public sealed class RecientesDeVerificarTests : IDisposable
{
    private readonly EscenarioDeVerificacion _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Tocar_un_reciente_lo_abre_en_Verificar_con_sus_firmas()
    {
        var firmado = _e.Firmar(_e.Confiable, "Acta_firmado.pdf");
        _e.AlmacenDeRecientes.Guardar([new RecienteDeFirmado(firmado, "Acta_firmado.pdf", null, DateTimeOffset.UtcNow)]);
        await _e.Navegacion.IniciarAsync();

        await _e.Mesa.AbrirRecienteCommand.ExecuteAsync(_e.Mesa.Recientes[0]);

        var vm = Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Acta_firmado.pdf", vm.NombreDelArchivo);
        Assert.True(vm.HayFirmas);
        Assert.Equal("Válida", Assert.Single(vm.Firmas).Palabra);
        Assert.Equal(Path.GetFileName(firmado), vm.NombreDelArchivo);
    }

    [Fact]
    public async Task Un_reciente_cuyo_archivo_ya_no_existe_sale_de_la_lista_y_Verificar_lo_explica_en_ambar()
    {
        var ruta = _e.Entorno.Ruta("Borrado_firmado.pdf");
        _e.AlmacenDeRecientes.Guardar([new RecienteDeFirmado(ruta, "Borrado_firmado.pdf", 2, DateTimeOffset.UtcNow)]);
        await _e.Navegacion.IniciarAsync();
        Assert.True(_e.Mesa.HayRecientes);

        await _e.Mesa.AbrirRecienteCommand.ExecuteAsync(_e.Mesa.Recientes[0]);

        var vm = Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        Assert.True(vm.HayError);
        Assert.Equal("Ya no encontramos este archivo.", vm.ErrorFrase);
        Assert.Equal(GravedadDeError.Aviso, vm.ErrorGravedad);
        Assert.Equal("Elegir otro PDF", vm.ErrorSalida);
        Assert.False(vm.HayFirmas);
        Assert.False(vm.SinFirmas);
        Assert.Empty(_e.AlmacenDeRecientes.Leer());

        await vm.VolverCommand.ExecuteAsync(null);

        Assert.Same(_e.Mesa, _e.Navegacion.Visible);
        Assert.Empty(_e.Mesa.Recientes);
        Assert.False(_e.Mesa.HayRecientes);
    }
}
