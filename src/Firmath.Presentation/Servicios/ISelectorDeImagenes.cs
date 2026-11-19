namespace Firmath.Presentation.Servicios;

/// <summary>Selector de imágenes de la plataforma. Devuelve <see langword="null"/> si el usuario cancela.</summary>
public interface ISelectorDeImagenes
{
    /// <summary>Elige un PNG o un JPG: la foto de la firma o el logo.</summary>
    Task<string?> ElegirImagenAsync();
}
