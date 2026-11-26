// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Firma;

/// <summary>Por qué no se puede guardar una apariencia, sin textos de interfaz.</summary>
public enum ErrorDeApariencia
{
    /// <summary>Falta el trazo, el texto o la imagen.</summary>
    Vacia,

    /// <summary>La imagen no es un PNG ni un JPG.</summary>
    ImagenNoValida,

    /// <summary>Se pidió el logo pero no hay ninguno, o no es un PNG.</summary>
    LogoNoValido,

    /// <summary>No hay PNG final: la app no pudo generarlo.</summary>
    SinPng,
}

/// <summary>Caso de uso CrearApariencia: comprueba la apariencia y la guarda.</summary>
public sealed class CrearApariencia(IAparienciaStore almacen)
{
    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>La apariencia guardada, o null si todavía no hay.</summary>
    public Apariencia? Actual() => almacen.Cargar();

    /// <summary>Guarda la apariencia y devuelve null, o devuelve por qué no sirve (y no guarda nada).</summary>
    public ErrorDeApariencia? Ejecutar(Apariencia apariencia)
    {
        ArgumentNullException.ThrowIfNull(apariencia);

        if (Comprobar(apariencia) is { } error)
        {
            return error;
        }

        almacen.Guardar(apariencia);
        return null;
    }

    private static ErrorDeApariencia? Comprobar(Apariencia a)
    {
        var vacia = a.Tipo switch
        {
            TipoDeApariencia.Trazo => !a.Trazos.Any(t => t.Count > 0),
            TipoDeApariencia.Texto => string.IsNullOrWhiteSpace(a.Texto),
            _ => a.Imagen is not { Length: > 0 },
        };
        if (vacia)
        {
            return ErrorDeApariencia.Vacia;
        }

        if (a.Tipo == TipoDeApariencia.Imagen && !EsPngOJpg(a.Imagen!))
        {
            return ErrorDeApariencia.ImagenNoValida;
        }

        if (a.Opciones.Logo && (a.Logo is not { Length: > 0 } || !a.Logo.AsSpan().StartsWith(FirmaPng)))
        {
            return ErrorDeApariencia.LogoNoValido;
        }

        return a.Png.Length == 0 ? ErrorDeApariencia.SinPng : null;
    }

    private static bool EsPngOJpg(byte[] bytes) =>
        bytes.AsSpan().StartsWith(FirmaPng) || bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]);
}
