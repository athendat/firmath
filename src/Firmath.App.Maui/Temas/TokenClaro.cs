// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Microsoft.Maui.Controls.Xaml;

namespace Firmath.App.Maui.Temas;

/// <summary>
/// Extensión de marcado <c>{t:TokenClaro clave}</c>: el color de Papel de una clave, fijo, sin enlace de tema. Es para el
/// papel real (la hoja, la firma sobre el papel y lo que se estampa), que se ve claro en los dos temas. Solo sirve para
/// propiedades de tipo <see cref="Color"/>; para un pincel, un <c>SolidColorBrush</c> con este color.
/// </summary>
[ContentProperty(nameof(Clave))]
public sealed class TokenClaro : IMarkupExtension<Color>
{
    /// <summary>Nombre del token, tal como está en Papel.xaml (p. ej. <c>papel-hoja</c>).</summary>
    public string Clave { get; set; } = string.Empty;

    public Color ProvideValue(IServiceProvider serviceProvider) => Tokens.ColorClaro(Clave);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
