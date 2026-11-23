// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

using Firmath.Core.Pdf;

using iText.Kernel.Pdf;
using iText.Signatures;

namespace Firmath.Pdf.IText;

/// <summary>
/// Entrega a <see cref="PeticionDeFirmaPdf.FirmarCms"/> los bytes firmados (los dos tramos del /ByteRange) y devuelve
/// el CMS que construye el llamador, con el sello de tiempo como atributo no firmado si se pide (.NET puro, nota §3.2).
/// </summary>
internal sealed class ContenedorExterno(PeticionDeFirmaPdf peticion, int reserva) : IExternalSignatureContainer
{
    private const string OidSelloDeTiempo = "1.2.840.113549.1.9.16.2.14";

    public bool ConSello { get; private set; }

    public byte[] Sign(Stream data)
    {
        using var copia = new MemoryStream();
        data.CopyTo(copia);
        var firmados = copia.ToArray();
        var cms = peticion.FirmarCms(firmados);
        if (peticion.SellarTiempo is { } sellar)
        {
            try
            {
                cms = Sellar(firmados, cms, sellar);
                ConSello = true;
            }
#pragma warning disable CA1031 // El sello es opcional: cualquier fallo deja la firma en B-B y Core lo indica.
            catch (Exception)
#pragma warning restore CA1031
            {
                ConSello = false;
            }
        }
        if (cms.Length > reserva) throw new PdfEngineException(FalloPdf.FirmaNoCabe);
        return cms;
    }

    public void ModifySigningDictionary(PdfDictionary signDic)
    {
        ArgumentNullException.ThrowIfNull(signDic);
        signDic.Put(PdfName.Filter, PdfName.Adobe_PPKLite);
        signDic.Put(PdfName.SubFilter, PdfName.ETSI_CAdES_DETACHED);
    }

    private byte[] Sellar(byte[] firmados, byte[] cms, SelloDeTiempoExterno sellar)
    {
        var sc = new SignedCms(new ContentInfo(firmados), detached: true);
        sc.Decode(cms);
        var firmante = sc.SignerInfos[0];
        var peticionDeSello = Rfc3161TimestampRequest.CreateFromSignerInfo(firmante, Hash(peticion.Hash), requestSignerCertificates: true);
        var token = sellar(peticionDeSello.GetMessageHash().ToArray(), peticion.Hash);
        firmante.AddUnsignedAttribute(new AsnEncodedData(OidSelloDeTiempo, token));
        return sc.Encode();
    }

    private static HashAlgorithmName Hash(AlgoritmoHash hash) => hash switch
    {
        AlgoritmoHash.Sha384 => HashAlgorithmName.SHA384,
        AlgoritmoHash.Sha512 => HashAlgorithmName.SHA512,
        _ => HashAlgorithmName.SHA256,
    };
}
