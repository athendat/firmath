using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Temas;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>Almacén de ajustes en memoria: "persiste" entre instancias de los ViewModels de una misma prueba.</summary>
internal sealed class AlmacenDeAjustesEnMemoria : ISettingsStore
{
    private AjustesDeUsuario? _guardados;

    /// <summary>Si true, guardar lanza el error que daría Windows al no poder escribir.</summary>
    public bool FallaAlGuardar { get; set; }

    public AjustesDeUsuario Cargar(string carpetaPorDefecto) =>
        _guardados ?? AjustesDeUsuario.Predeterminados(carpetaPorDefecto);

    public void Guardar(AjustesDeUsuario ajustes)
    {
        ArgumentNullException.ThrowIfNull(ajustes);
        if (FallaAlGuardar)
        {
            throw new UnauthorizedAccessException("Sin permiso para escribir ajustes.");
        }

        _guardados = ajustes;
    }
}

/// <summary>Tema que anota qué se aplicó, sin tocar ninguna ventana.</summary>
internal sealed class TemaSimulado : IThemeService
{
    public Tema Actual { get; private set; } = Tema.DelSistema;

    public void Aplicar(Tema tema)
    {
        Actual = tema;
    }
}
