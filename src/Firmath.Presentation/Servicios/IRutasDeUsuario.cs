namespace Firmath.Presentation.Servicios;

/// <summary>Carpetas del usuario que depende de la plataforma.</summary>
public interface IRutasDeUsuario
{
    /// <summary>La carpeta donde se guardan los firmados por defecto (FIRMATH\Firmados dentro de %APPDATA% en Windows).</summary>
    string CarpetaDeFirmados { get; }
}
