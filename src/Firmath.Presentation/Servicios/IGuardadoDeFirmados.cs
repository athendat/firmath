// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;

namespace Firmath.Presentation.Servicios;

/// <summary>Dónde quedó el firmado. Con <see cref="Error"/>, no se guardó.</summary>
/// <param name="Ruta">La ruta o la URI de la plataforma (en Android, <c>content://</c> de MediaStore).</param>
/// <param name="Nombre">El nombre final del archivo, que la plataforma puede haber cambiado.</param>
/// <param name="Error">Por qué no se pudo guardar: sin espacio o sin permiso.</param>
public sealed record FirmadoGuardado(string? Ruta, string? Nombre, ErrorDeFirma? Error)
{
    /// <summary>Un guardado que falló.</summary>
    public static FirmadoGuardado ConError(ErrorDeFirma error) => new(null, null, error);
}

/// <summary>
/// Lleva el firmado, ya escrito y comprobado en la carpeta de <see cref="IRutasDeUsuario.CarpetaDeFirmados"/>, a su
/// sitio definitivo. En Windows ya está en él; en Android se copia a Archivos › FIRMATH › Firmados con MediaStore.
/// </summary>
public interface IGuardadoDeFirmados
{
    /// <summary>
    /// Si el firmado acaba en el teléfono, en una carpeta que no se elige (Android). Cambia los textos de la carpeta
    /// y la salida de los errores al guardar.
    /// </summary>
    bool EnElTelefono { get; }

    /// <summary>Guarda el firmado de <paramref name="rutaDelFirmado"/>.</summary>
    Task<FirmadoGuardado> GuardarAsync(string rutaDelFirmado);
}

/// <summary>El guardado de escritorio: el firmado ya está en la carpeta elegida.</summary>
internal sealed class GuardadoEnLaCarpeta : IGuardadoDeFirmados
{
    public bool EnElTelefono => false;

    public Task<FirmadoGuardado> GuardarAsync(string rutaDelFirmado) =>
        Task.FromResult(new FirmadoGuardado(rutaDelFirmado, Path.GetFileName(rutaDelFirmado), null));
}
