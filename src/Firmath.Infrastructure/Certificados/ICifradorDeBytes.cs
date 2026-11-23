// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;

namespace Firmath.Infrastructure.Certificados;

/// <summary>
/// Cifra y descifra bytes con una clave que la plataforma guarda (en Android, AES-GCM con una clave de
/// Android Keystore). Si no puede descifrar (clave perdida, datos alterados) lanza
/// <see cref="CryptographicException"/>.
/// </summary>
public interface ICifradorDeBytes
{
    /// <param name="claro">Lo que se cifra.</param>
    /// <param name="datosAsociados">Datos autenticados (AAD): ligan el cifrado a su uso; hay que darlos iguales al descifrar.</param>
    /// <returns>Un blob en el formato de <see cref="BlobAesGcm"/>.</returns>
    byte[] Cifrar(byte[] claro, byte[] datosAsociados);

    /// <exception cref="CryptographicException">No se pudo descifrar.</exception>
    byte[] Descifrar(byte[] blob, byte[] datosAsociados);
}

/// <summary>
/// Formato del blob cifrado: versión (1) | longitud del IV | IV | cifrado seguido de la etiqueta de 16 bytes.
/// Keystore genera el IV, por eso va dentro del blob.
/// </summary>
public static class BlobAesGcm
{
    private const byte Version = 1;
    private const int TamanoDeLaEtiqueta = 16;

    public static byte[] Empaquetar(byte[] iv, byte[] cifradoConEtiqueta)
    {
        ArgumentNullException.ThrowIfNull(iv);
        ArgumentNullException.ThrowIfNull(cifradoConEtiqueta);
        if (iv.Length > byte.MaxValue)
        {
            throw new ArgumentException("El IV es demasiado largo.", nameof(iv));
        }

        return [Version, (byte)iv.Length, .. iv, .. cifradoConEtiqueta];
    }

    /// <exception cref="CryptographicException">El blob no tiene el formato esperado.</exception>
    public static (byte[] Iv, byte[] CifradoConEtiqueta) Desempaquetar(byte[] blob)
    {
        ArgumentNullException.ThrowIfNull(blob);
        if (blob.Length < 2 || blob[0] != Version)
        {
            throw new CryptographicException("El archivo cifrado no tiene un formato conocido.");
        }

        var n = blob[1];
        if (n == 0 || blob.Length < 2 + n + TamanoDeLaEtiqueta)
        {
            throw new CryptographicException("El archivo cifrado está incompleto.");
        }

        return (blob[2..(2 + n)], blob[(2 + n)..]);
    }
}
