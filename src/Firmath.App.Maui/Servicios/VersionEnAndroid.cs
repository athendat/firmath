// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.App.Maui.Servicios;

/// <summary>La versión de la app Android, de su manifiesto. El pie de Ajustes no se muestra en el teléfono; el valor solo existe para la costura.</summary>
public sealed class VersionEnAndroid : IVersionDelProducto
{
    /// <inheritdoc />
    public string Version { get; } = Microsoft.Maui.ApplicationModel.AppInfo.Current.VersionString;
}
