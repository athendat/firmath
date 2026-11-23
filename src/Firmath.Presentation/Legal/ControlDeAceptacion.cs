// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;

namespace Firmath.Presentation.Legal;

/// <summary>
/// Si el usuario aceptó los textos legales de esta versión. Los textos solo rigen al aceptarlos: una versión de la app
/// con textos nuevos (otra <see cref="TextosLegales.Version"/>) los vuelve a pedir. Vive mientras dure la app.
/// </summary>
public sealed class ControlDeAceptacion(IAceptacionStore almacen, IClock reloj)
{
    // Aceptados en esta sesión: vale aunque no se haya podido guardar (entonces se piden de nuevo al reabrir la app).
    private bool _enEstaSesion;

    /// <summary>Si se aceptaron los textos de esta versión, ahora o en una sesión anterior.</summary>
    public bool EstaAceptada =>
        _enEstaSesion || string.Equals(almacen.Leer()?.Version, TextosLegales.Version, StringComparison.Ordinal);

    /// <summary>Si alguna vez se aceptó una versión anterior (para decir «Actualizamos los textos»).</summary>
    public bool HayUnaAnterior => almacen.Leer() is { } anterior
        && !string.Equals(anterior.Version, TextosLegales.Version, StringComparison.Ordinal);

    /// <summary>
    /// Da por aceptados los textos de esta versión y lo guarda con la hora del equipo. Si no se puede guardar, lanza
    /// <see cref="IOException"/> o <see cref="UnauthorizedAccessException"/>, pero la aceptación vale para esta sesión.
    /// </summary>
    public void Aceptar()
    {
        _enEstaSesion = true;
        almacen.Guardar(new AceptacionDeTextos(TextosLegales.Version, reloj.Ahora));
    }
}
