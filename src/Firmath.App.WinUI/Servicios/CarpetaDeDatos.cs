// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.App.WinUI.Servicios;

/// <summary>La carpeta de datos de la app: ApplicationData.LocalFolder, o una propia si no hay identidad de paquete.</summary>
internal static class CarpetaDeDatos
{
    public static string Ruta { get; } = Calcular();

    private static string Calcular()
    {
        try
        {
            return global::Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        }
        catch (InvalidOperationException)
        {
            // Sin identidad (perfil sin empaquetar): una carpeta propia en LocalApplicationData.
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FIRMATH");
        }
    }
}
