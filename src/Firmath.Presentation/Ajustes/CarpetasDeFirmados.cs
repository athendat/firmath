// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Ajustes;

/// <summary>
/// Las carpetas por defecto de los firmados. En Windows es FIRMATH\Firmados en la carpeta del usuario
/// (C:\Users\&lt;usuario&gt;): fuera de Documentos, Escritorio, Imágenes, Vídeos y Música, que el Acceso controlado a
/// carpetas de Defender bloquea, y fuera de %APPDATA%, que MSIX redirige a una copia privada del paquete que el
/// Explorador y los lectores de PDF no ven.
/// </summary>
public static class CarpetasDeFirmados
{
    /// <summary>La carpeta por defecto: FIRMATH\Firmados dentro de la carpeta del usuario.</summary>
    public static string Predeterminada(string carpetaDelUsuario) =>
        Path.Combine(carpetaDelUsuario, "FIRMATH", "Firmados");

    /// <summary>
    /// Las carpetas por defecto de versiones anteriores: Documentos\Firmados y %APPDATA%\FIRMATH\Firmados. Un ajuste
    /// guardado con una de ellas se migra a la actual.
    /// </summary>
    public static IReadOnlyList<string> AntiguasPredeterminadas =>
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Firmados"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FIRMATH", "Firmados"),
    ];

    /// <summary>Compara dos rutas sin distinguir mayúsculas, con los separadores normalizados y sin la barra final.</summary>
    internal static bool SonLaMisma(string a, string b) =>
        string.Equals(Normalizar(a), Normalizar(b), StringComparison.OrdinalIgnoreCase);

    private static string Normalizar(string ruta) => ruta.Replace('/', '\\').TrimEnd('\\');
}
