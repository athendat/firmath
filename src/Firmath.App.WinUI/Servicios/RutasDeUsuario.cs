using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Servicios;

using Windows.Storage;

namespace Firmath.App.WinUI.Servicios;

/// <summary>Las carpetas del usuario en Windows.</summary>
public sealed class RutasDeUsuario : IRutasDeUsuario
{
    /// <inheritdoc />
    public string CarpetaDeFirmados { get; } =
        CarpetasDeFirmados.Predeterminada(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    /// <summary>
    /// La carpeta de datos de la app (LocalState del paquete MSIX). Sin identidad de paquete (perfil
    /// sin empaquetar, pruebas), usa %LOCALAPPDATA%\FIRMATH.
    /// </summary>
    public static string CarpetaDeDatos
    {
        get
        {
            try
            {
                return ApplicationData.Current.LocalFolder.Path;
            }
            catch (InvalidOperationException)
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FIRMATH");
            }
        }
    }
}
