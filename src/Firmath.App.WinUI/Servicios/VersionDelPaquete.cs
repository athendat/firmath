// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// La versión del producto en Windows: la del paquete MSIX (X.Y.Z, sin la revisión). Sin identidad de paquete
/// (perfil sin empaquetar, pruebas), usa la versión del ensamblado.
/// </summary>
public sealed class VersionDelPaquete : IVersionDelProducto
{
    /// <inheritdoc />
    public string Version { get; } = Calcular();

    private static string Calcular()
    {
        var (mayor, menor, compilacion) = Leer();
        return $"{mayor}.{menor}.{compilacion}";
    }

    private static (int Mayor, int Menor, int Compilacion) Leer()
    {
        try
        {
            var version = global::Windows.ApplicationModel.Package.Current.Id.Version;
            return (version.Major, version.Minor, version.Build);
        }
        catch (InvalidOperationException)
        {
            var version = typeof(VersionDelPaquete).Assembly.GetName().Version ?? new Version(0, 0, 0);
            return (version.Major, version.Minor, version.Build);
        }
    }
}
