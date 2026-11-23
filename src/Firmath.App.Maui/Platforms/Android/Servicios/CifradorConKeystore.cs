// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CryptographicException = System.Security.Cryptography.CryptographicException;

using Android.Security.Keystore;

using Firmath.Infrastructure.Certificados;

using Java.Security;

using Javax.Crypto;
using Javax.Crypto.Spec;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// AES-GCM de 256 bits con una clave de Android Keystore que no sale del almacén seguro del teléfono.
/// Keystore genera el IV en cada cifrado; va dentro del blob (ver <see cref="BlobAesGcm"/>). No pide huella ni
/// PIN: la clave no se invalida al cambiar el bloqueo de pantalla. Es la costura S4 del ticket 19 (manual).
/// </summary>
public sealed class CifradorConKeystore : ICifradorDeBytes
{
    private const string Alias = "firmath.certificados.v1";
    private const string Proveedor = "AndroidKeyStore";
    private const string Transformacion = "AES/GCM/NoPadding";
    private const int BitsDeLaEtiqueta = 128;

    /// <inheritdoc />
    public byte[] Cifrar(byte[] claro, byte[] datosAsociados)
    {
        ArgumentNullException.ThrowIfNull(claro);
        ArgumentNullException.ThrowIfNull(datosAsociados);
        try
        {
            using var cifrador = Cipher.GetInstance(Transformacion)!;
            cifrador.Init(Javax.Crypto.CipherMode.EncryptMode, ObtenerOCrearClave());
            cifrador.UpdateAAD(datosAsociados);
            var iv = cifrador.GetIV()!;
            var cifrado = cifrador.DoFinal(claro)!;
            return BlobAesGcm.Empaquetar(iv, cifrado);
        }
        catch (Exception ex) when (EsDeCriptografia(ex))
        {
            throw new CryptographicException("No se pudo cifrar con Android Keystore.", ex);
        }
    }

    /// <inheritdoc />
    public byte[] Descifrar(byte[] blob, byte[] datosAsociados)
    {
        ArgumentNullException.ThrowIfNull(blob);
        ArgumentNullException.ThrowIfNull(datosAsociados);
        var (iv, cifrado) = BlobAesGcm.Desempaquetar(blob);
        try
        {
            if (ObtenerClave() is not { } clave)
            {
                // La clave ya no existe (datos de otro teléfono, o Keystore reiniciado).
                throw new CryptographicException("La clave del almacén de certificados ya no existe.");
            }

            using var cifrador = Cipher.GetInstance(Transformacion)!;
            cifrador.Init(Javax.Crypto.CipherMode.DecryptMode, clave, new GCMParameterSpec(BitsDeLaEtiqueta, iv));
            cifrador.UpdateAAD(datosAsociados);
            return cifrador.DoFinal(cifrado)!;
        }
        catch (Exception ex) when (EsDeCriptografia(ex))
        {
            // AEADBadTagException, KeyPermanentlyInvalidatedException, UnrecoverableKeyException...
            throw new CryptographicException("No se pudo descifrar con Android Keystore.", ex);
        }
    }

    // Los errores de Java (GeneralSecurityException y parientes) se convierten en CryptographicException,
    // que el almacén trata como «certificados perdidos» sin colgar la app.
    private static bool EsDeCriptografia(Exception ex) =>
        ex is GeneralSecurityException or Java.Lang.IllegalStateException or Java.Lang.IllegalArgumentException
            or Java.IO.IOException;

    private static IKey? ObtenerClave()
    {
        var almacen = KeyStore.GetInstance(Proveedor)!;
        almacen.Load(null);
        return almacen.GetKey(Alias, null);
    }

    private static IKey ObtenerOCrearClave()
    {
        if (ObtenerClave() is { } existente)
        {
            return existente;
        }

        var generador = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, Proveedor)!;
        generador.Init(new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
            .SetBlockModes(KeyProperties.BlockModeGcm)!
            .SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)!
            .SetKeySize(256)!
            .Build());
        return generador.GenerateKey()!;
    }
}
