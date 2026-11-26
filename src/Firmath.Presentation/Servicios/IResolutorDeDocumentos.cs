// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Servicios;

/// <summary>
/// Convierte la ruta que guarda un reciente en un archivo que se pueda leer. En Windows es la propia ruta; en Android el
/// reciente guarda una URI <c>content://</c> de MediaStore y hay que copiarla a la caché.
/// </summary>
public interface IResolutorDeDocumentos
{
    /// <summary>La ruta local del archivo, o <see langword="null"/> si ya no existe o no se puede leer.</summary>
    Task<string?> ObtenerRutaLocalAsync(string ruta);
}

/// <summary>El de escritorio: la ruta es la del archivo y existe o no existe.</summary>
internal sealed class ResolutorDeRutaLocal : IResolutorDeDocumentos
{
    public Task<string?> ObtenerRutaLocalAsync(string ruta) =>
        Task.FromResult<string?>(File.Exists(ruta) ? ruta : null);
}
