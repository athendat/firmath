using Firmath.Presentation.Mesa;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

public sealed class MesaViewModelTests
{
    [Fact]
    public void La_Mesa_vacia_muestra_los_textos_del_diseno()
    {
        using var proveedor = new ServiceCollection().AddFirmathPresentation().BuildServiceProvider();

        var mesa = proveedor.GetRequiredService<MesaViewModel>();

        Assert.Equal("Firmar un documento", mesa.Titulo);
        Assert.Equal("Abre el PDF, coloca tu firma y fírmalo. Tres pasos.", mesa.Indicacion);
        Assert.Equal(
            "Aquí verás los documentos que firmes. Tu original nunca se toca: siempre guardamos una copia nueva.",
            mesa.SinRecientes);
    }
}
