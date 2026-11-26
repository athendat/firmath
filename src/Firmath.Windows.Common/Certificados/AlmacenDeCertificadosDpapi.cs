// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Text.Json;

using Firmath.Core.Certificados;

namespace Firmath.Windows.Common.Certificados;

/// <summary>
/// Recuerda los certificados en un solo archivo cifrado con DPAPI de la cuenta de Windows (CurrentUser).
/// Se guarda el .p12 tal cual lo entregó la autoridad, que ya viene cifrado con su contraseña; la
/// contraseña nunca se guarda. DPAPI lo cifra una segunda vez, junto con los datos visibles.
/// </summary>
public sealed class AlmacenDeCertificadosDpapi : ICertificateStore
{
    /// <summary>Nombre del archivo dentro de la carpeta del almacén.</summary>
    public const string NombreDelArchivo = "certificados.dpapi";

    // Entropía propia de FIRMATH: otra app de la misma cuenta no abre el archivo con una llamada genérica.
    private static readonly byte[] Entropia = "FIRMATH.certificados.v1"u8.ToArray();

    private readonly string _ruta;

    /// <param name="carpeta">Carpeta de datos de la app (en Windows, ApplicationData.LocalFolder).</param>
    public AlmacenDeCertificadosDpapi(string carpeta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(carpeta);
        _ruta = Path.Combine(carpeta, NombreDelArchivo);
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
            claro = ProtectedData.Unprotect(File.ReadAllBytes(_ruta), Entropia, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<List<CertificadoGuardado>>(claro) ?? [];
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            // Otra cuenta, otro equipo o un archivo dañado: no se puede abrir y se empieza de cero.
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
        byte[] protegido;
        try
        {
            protegido = ProtectedData.Protect(claro, Entropia, DataProtectionScope.CurrentUser);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(claro);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_ruta)!);

        // Se escribe en un temporal y se renombra: un corte a medias no deja el archivo roto.
        var temporal = _ruta + ".tmp";
        File.WriteAllBytes(temporal, protegido);
        File.Move(temporal, _ruta, overwrite: true);
    }
}
