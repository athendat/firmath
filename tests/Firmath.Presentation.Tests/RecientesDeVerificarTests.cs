// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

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
        Assert.True(vm.HayArchivo);
        Assert.True(vm.HayFirmas);
        Assert.Equal("No comprobada", Assert.Single(vm.Firmas).Palabra);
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
        Assert.Equal("Archivo no encontrado", vm.ErrorPalabra);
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

/// <summary>S3: en Android el reciente guarda una URI de MediaStore, que se resuelve a una copia local antes de verificar.</summary>
public sealed class RecientesConUriTests : IDisposable
{
    private const string Uri = "content://media/external/file/7";

    private readonly EscenarioDeVerificacion _e = new();

    public void Dispose() => _e.Dispose();

    [Fact]
    public async Task Un_reciente_con_URI_se_verifica_con_el_nombre_guardado()
    {
        _e.Uris.Archivos[Uri] = _e.Firmar(_e.Confiable, "copia-en-cache.pdf");
        _e.AlmacenDeRecientes.Guardar([new RecienteDeFirmado(Uri, "Contrato_firmado.pdf", 3, DateTimeOffset.UtcNow)]);
        await _e.Navegacion.IniciarAsync();

        await _e.Mesa.AbrirRecienteCommand.ExecuteAsync(_e.Mesa.Recientes[0]);

        var vm = Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        Assert.Equal([Uri], _e.Uris.Consultadas);
        Assert.Equal("Contrato_firmado.pdf", vm.NombreDelArchivo);
        Assert.Equal("No comprobada", Assert.Single(vm.Firmas).Palabra);
        Assert.Single(_e.AlmacenDeRecientes.Leer());
    }

    [Fact]
    public async Task Un_reciente_con_URI_que_ya_no_se_puede_abrir_sale_de_la_lista()
    {
        _e.AlmacenDeRecientes.Guardar([new RecienteDeFirmado(Uri, "Contrato_firmado.pdf", 3, DateTimeOffset.UtcNow)]);
        await _e.Navegacion.IniciarAsync();

        await _e.Mesa.AbrirRecienteCommand.ExecuteAsync(_e.Mesa.Recientes[0]);

        var vm = Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);
        Assert.Equal("Archivo no encontrado", vm.ErrorPalabra);
        Assert.Equal("Ya no encontramos este archivo.", vm.ErrorFrase);
        Assert.Empty(_e.AlmacenDeRecientes.Leer());
    }

    [Fact]
    public async Task Firmar_este_documento_desde_Verificar_usa_la_copia_local_y_no_la_URI()
    {
        var local = _e.Firmar(_e.Confiable, "copia-en-cache.pdf");
        _e.Uris.Archivos[Uri] = local;
        _e.AlmacenDeRecientes.Guardar([new RecienteDeFirmado(Uri, "Contrato_firmado.pdf", 3, DateTimeOffset.UtcNow)]);
        await _e.Navegacion.IniciarAsync();
        await _e.Mesa.AbrirRecienteCommand.ExecuteAsync(_e.Mesa.Recientes[0]);
        var vm = Assert.IsType<VerificarViewModel>(_e.Navegacion.Visible);

        await vm.FirmarEsteCommand.ExecuteAsync(null);

        // Sin certificado en la sesión, abrir el PDF pasa por Importar con la copia local. Si hubiera usado la URI, la
        // Mesa habría mostrado "PDF dañado" en lugar de seguir.
        Assert.IsType<Firmath.Presentation.Importar.ImportarCertificadoViewModel>(_e.Navegacion.Visible);
    }
}
