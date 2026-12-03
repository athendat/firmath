// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Temas;

/// <summary>El tema de la app que elige el usuario en Ajustes.</summary>
public enum Tema
{
    /// <summary>
    /// Del sistema: Como Windows en Windows, o la opción equivalente en Android. Siempre en su variante clara, aunque el
    /// sistema esté en modo oscuro (la 1.0 no tiene modo oscuro, ADR 0007).
    /// </summary>
    DelSistema,

    /// <summary>Papel (por defecto).</summary>
    Claro,
}

/// <summary>Aplica el tema a la app. El PDF siempre se ve con su color real.</summary>
public interface IThemeService
{
    /// <summary>El tema elegido.</summary>
    Tema Actual { get; }

    /// <summary>Aplica <paramref name="tema"/> en caliente a todas las ventanas.</summary>
    void Aplicar(Tema tema);
}
