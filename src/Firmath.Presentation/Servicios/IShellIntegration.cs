// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>
/// La integración con el shell de la plataforma: en Windows, «Firmar con FIRMATH» en el menú del Explorador. Entrega
/// los archivos con los que se activa la app, tanto si estaba cerrada como si ya estaba abierta.
/// </summary>
public interface IShellIntegration
{
    /// <summary>
    /// A partir de ahora, cada archivo que llegue se entrega a <paramref name="recibir"/>, en el hilo de la interfaz. Si la app
    /// se abrió con un archivo, se entrega enseguida.
    /// </summary>
    void AlRecibirArchivo(Func<string, Task> recibir);
}

/// <summary>Las plataformas sin menú del Explorador (Android usa Compartir → FIRMATH). Cada plataforma registra el suyo encima.</summary>
internal sealed class SinIntegracionConElShell : IShellIntegration
{
    public void AlRecibirArchivo(Func<string, Task> recibir)
    {
    }
}
