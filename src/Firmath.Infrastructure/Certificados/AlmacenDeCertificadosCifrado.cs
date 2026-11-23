// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Text.Json;

using Firmath.Core.Certificados;

namespace Firmath.Infrastructure.Certificados;

/// <summary>
/// Recuerda los certificados en un solo archivo cifrado con <see cref="ICifradorDeBytes"/>. Se guarda el
/// .p12 tal cual lo entregó la autoridad (ya cifrado con su contraseña, que nunca se guarda); el cifrador
/// de la plataforma lo cifra otra vez junto con los datos visibles. Es el almacén de Android.
/// </summary>
public sealed class AlmacenDeCertificadosCifrado : ICertificateStore
{
    /// <summary>Nombre del archivo dentro de la carpeta del almacén.</summary>
    public const string NombreDelArchivo = "certificados.bin";

    private static readonly byte[] DatosAsociados = "FIRMATH.certificados.v1"u8.ToArray();

    private readonly string _ruta;
    private readonly ICifradorDeBytes _cifrador;

    /// <param name="carpeta">Carpeta privada de la app que la copia de seguridad excluye.</param>
    /// <param name="cifrador">El cifrador de la plataforma.</param>
    public AlmacenDeCertificadosCifrado(string carpeta, ICifradorDeBytes cifrador)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(carpeta);
        ArgumentNullException.ThrowIfNull(cifrador);
        _ruta = Path.Combine(carpeta, NombreDelArchivo);
        _cifrador = cifrador;
    }

    /// <inheritdoc />
    public IReadOnlyList<CertificadoGuardado> Listar()
    {
        if (!File.Exists(_ruta))
        {
            return [];
        }

        byte[]? claro = null;
        try
        {
            claro = _cifrador.Descifrar(File.ReadAllBytes(_ruta), DatosAsociados);
            return JsonSerializer.Deserialize<List<CertificadoGuardado>>(claro) ?? [];
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            // Clave perdida o archivo dañado: no se puede abrir y se empieza de cero.
            return [];
        }
        finally
        {
            if (claro is not null)
            {
                CryptographicOperations.ZeroMemory(claro);
            }
        }
    }

    /// <inheritdoc />
    public void Guardar(CertificadoGuardado certificado)
    {
        ArgumentNullException.ThrowIfNull(certificado);
        var lista = Listar().Where(c => c.Datos.Huella != certificado.Datos.Huella).ToList();
        lista.Add(certificado);
        Escribir(lista);
    }

    /// <inheritdoc />
    public void Quitar(string huella)
    {
        ArgumentNullException.ThrowIfNull(huella);
        Escribir([.. Listar().Where(c => c.Datos.Huella != huella)]);
    }

    private void Escribir(List<CertificadoGuardado> lista)
    {
        var claro = JsonSerializer.SerializeToUtf8Bytes(lista);
        byte[] cifrado;
        try
        {
            cifrado = _cifrador.Cifrar(claro, DatosAsociados);
        }
        catch (CryptographicException ex)
        {
            // Que el ViewModel lo muestre como cualquier otro fallo al guardar.
            throw new IOException("No se pudo cifrar el almacén de certificados.", ex);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(claro);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_ruta)!);

        // Se escribe en un temporal y se renombra: un corte a medias no deja el archivo roto.
        var temporal = _ruta + ".tmp";
        File.WriteAllBytes(temporal, cifrado);
        File.Move(temporal, _ruta, overwrite: true);
    }
}
