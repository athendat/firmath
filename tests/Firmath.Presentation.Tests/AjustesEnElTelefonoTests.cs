// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Tests.Dobles;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>S3: Ajustes con los textos del diseño móvil. En el teléfono la carpeta de firmados no se elige.</summary>
public sealed class AjustesEnElTelefonoTests : IDisposable
{
    private readonly Escenario _telefono = new(plataforma: s => s.AddSingleton<ITextosDeAjustes, TextosDeAjustesMovil>());
    private readonly Escenario _escritorio = new();

    public void Dispose()
    {
        _telefono.Dispose();
        _escritorio.Dispose();
    }

    [Fact]
    public void Muestra_los_textos_del_diseno_movil()
    {
        var vm = _telefono.Crear<AjustesViewModel>();

        Assert.Equal("Dónde se guardan los firmados", vm.CarpetaEtiqueta);
        Assert.Equal("Archivos › FIRMATH › Firmados", vm.CarpetaMostrada);
        Assert.Equal("El PDF siempre se ve con su color real.", vm.TemaAyuda);
        Assert.Equal("Solo consulta si un certificado fue revocado. El documento nunca sale de tu teléfono.", vm.ComprobarAyuda);
        Assert.Equal("Pide la hora exacta a un servicio de sellado. Solo se envía una huella del documento; el documento nunca sale de tu teléfono.", vm.SelloAyuda);
        Assert.Equal("Recordar dónde coloco la firma", vm.RecordarEtiqueta);
        Assert.Equal("Editar mi firma", vm.EditarFirmaTexto);
        Assert.False(vm.PuedeCambiarCarpeta);
    }

    [Fact]
    public void En_el_escritorio_se_mantienen_los_textos_de_Windows_y_la_carpeta_se_cambia()
    {
        var vm = _escritorio.Crear<AjustesViewModel>();

        Assert.Equal("Carpeta de los documentos firmados", vm.CarpetaEtiqueta);
        Assert.Equal(vm.Carpeta, vm.CarpetaMostrada);
        Assert.Equal("Solo consulta si un certificado fue revocado. El documento nunca sale de tu PC.", vm.ComprobarAyuda);
        Assert.True(vm.PuedeCambiarCarpeta);
    }

    [Fact]
    public void El_tema_elegido_en_el_telefono_se_guarda_y_se_aplica()
    {
        var vm = _telefono.Crear<AjustesViewModel>();

        vm.ElegirOscuroCommand.Execute(null);

        Assert.Equal(Temas.Tema.Oscuro, _telefono.Temas.Actual);
        Assert.Equal(Temas.Tema.Oscuro, _telefono.AlmacenAjustes.Cargar(_telefono.Carpeta).Tema);
    }
}
