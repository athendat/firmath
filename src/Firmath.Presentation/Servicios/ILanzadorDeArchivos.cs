// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>Abre archivos con la aplicación del sistema y los muestra en su carpeta.</summary>
public interface ILanzadorDeArchivos
{
    /// <summary>Abre el archivo con el programa predeterminado del sistema.</summary>
    Task AbrirAsync(string ruta);

    /// <summary>Abre la carpeta del archivo y lo deja seleccionado.</summary>
    Task MostrarEnCarpetaAsync(string ruta);
}
