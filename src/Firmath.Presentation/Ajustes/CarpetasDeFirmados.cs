namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Las carpetas por defecto de los firmados. En Windows es FIRMATH\Firmados dentro de %APPDATA%: fuera de Documentos,
/// Escritorio, Imágenes, Vídeos y Música, que el Acceso controlado a carpetas de Defender bloquea.
/// </summary>
public static class CarpetasDeFirmados
{
    /// <summary>La carpeta por defecto nueva, dentro de la carpeta de datos de usuario (%APPDATA%).</summary>
    public static string Predeterminada(string carpetaAppData) =>
        Path.Combine(carpetaAppData, "FIRMATH", "Firmados");

    /// <summary>La carpeta por defecto de las versiones anteriores (Documentos\Firmados). Un ajuste guardado con ella se migra.</summary>
    public static string AntiguaPredeterminada =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Firmados");

    /// <summary>Compara dos rutas sin distinguir mayúsculas, con los separadores normalizados y sin la barra final.</summary>
    internal static bool SonLaMisma(string a, string b) =>
        string.Equals(Normalizar(a), Normalizar(b), StringComparison.OrdinalIgnoreCase);

    private static string Normalizar(string ruta) => ruta.Replace('/', '\\').TrimEnd('\\');
}
