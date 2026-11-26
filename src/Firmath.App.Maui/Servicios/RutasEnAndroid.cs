// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// En Android el firmado se escribe y se comprueba en la caché de la app; después
/// <see cref="GuardadoEnMediaStore"/> lo lleva a Archivos › FIRMATH › Firmados.
/// </summary>
public sealed class RutasEnAndroid : IRutasDeUsuario
{
    /// <inheritdoc />
    public string CarpetaDeFirmados { get; } = Path.Combine(FileSystem.CacheDirectory, "firmando");
}
