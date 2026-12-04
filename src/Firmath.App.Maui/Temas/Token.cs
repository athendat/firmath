// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.Maui.Controls.Xaml;

namespace Firmath.App.Maui.Temas;

/// <summary>
/// Extensión de marcado <c>{t:Token clave}</c>: un enlace de tema con el valor claro (Papel) y el oscuro (Papel
/// nocturno) de la clave. Sirve para colores y para la sombra. Una clave que no existe falla al cargar la vista.
/// </summary>
[ContentProperty(nameof(Clave))]
public sealed class Token : IMarkupExtension<BindingBase>
{
    /// <summary>Nombre del token, tal como está en las paletas (p. ej. <c>tinta</c>).</summary>
    public string Clave { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider)
    {
        var (claro, oscuro) = Tokens.ValoresDe(Clave);
        return new AppThemeBinding { Light = claro, Dark = oscuro };
    }

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
