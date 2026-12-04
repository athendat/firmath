// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Servicios;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// El tema de Android: asigna el interruptor de la aplicación (<c>UserAppTheme</c>). Claro fija Papel, Oscuro fija Papel
/// nocturno y Sistema devuelve la elección al teléfono. No guarda estado ni conoce colores: los valores de cada token los
/// resuelve <c>{t:Token}</c> con el interruptor, y las barras del sistema las repinta <see cref="BarrasDelSistema"/>.
/// </summary>
internal sealed class ServicioDeTemaEnLaApp : IServicioDeTema
{
    /// <inheritdoc />
    public void Aplicar(Tema tema) => Application.Current!.UserAppTheme = tema switch
    {
        Tema.Claro => AppTheme.Light,
        Tema.Oscuro => AppTheme.Dark,
        Tema.Sistema => AppTheme.Unspecified,
        _ => throw new ArgumentOutOfRangeException(nameof(tema), tema, "Tema desconocido."),
    };
}
