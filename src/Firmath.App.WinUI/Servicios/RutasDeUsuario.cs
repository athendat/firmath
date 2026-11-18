using Firmath.Presentation.Servicios;

namespace Firmath.App.WinUI.Servicios;

/// <summary>Las carpetas del usuario en Windows.</summary>
public sealed class RutasDeUsuario : IRutasDeUsuario
{
    /// <inheritdoc />
    public string CarpetaDeFirmados { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Firmados");
}
