using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Pdf;

using global::MiPdf;
using global::MiPdf.Images;
using global::MiPdf.Signatures;

namespace Firmath.Pdf.MiPdf;

/// <summary>
/// Motor PDF basado en miPDFlib (ADR 0001). Firma en dos pasos (<see cref="PdfSigner.PrepareExternalSignature"/> y
/// <see cref="PdfSigner.CompleteExternalSignature(PreparedSignature, byte[])"/>) para que el CMS lo construya el llamador.
/// Ningún tipo de miPDFlib aparece en su superficie pública (ADR 0003).
/// </summary>
public sealed class MiPdfEngine : IPdfEngine
{
    private const int ReservaSinSello = 16 * 1024;
    private const int ReservaConSello = 32 * 1024;

    public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) => throw new NotImplementedException();

    public ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion)
    {
        ArgumentNullException.ThrowIfNull(peticion);
        var original = File.ReadAllBytes(peticion.RutaOrigen);
        using var certificado = peticion.CertificadoFirmante is { } der ? X509CertificateLoader.LoadCertificate(der) : null;
        var opciones = new PdfSignatureOptions
        {
            FieldName = NombreDeCampoNuevo(),
            DigestAlgorithm = Hash(peticion.Hash),
            Password = peticion.ContrasenaPdf,
        };
        if (peticion.Colocacion is { } colocacion)
        {
            var r = colocacion.Rectangulo;
            opciones.PageNumber = colocacion.Pagina;
            opciones.Rectangle = PdfRectangle.FromCorners(r.Izquierda, r.Abajo, r.Derecha, r.Arriba);
            if (peticion.AparienciaPng is { } png)
            {
                opciones.Appearance = new PdfSignatureAppearance
                {
                    Image = PdfImage.FromBytes(png),
                    ImagePosition = SignatureImagePosition.ImageOnly,
                };
            }
        }

        var reserva = peticion.SellarTiempo is null ? ReservaSinSello : ReservaConSello;
        var preparada = Traducir(() => PdfSigner.PrepareExternalSignature(original, opciones, certificado, reserva), peticion.ContrasenaPdf);
        var cms = peticion.FirmarCms(preparada.GetSignedData());
        bool conSello = false;
        if (peticion.SellarTiempo is { } sellar)
        {
            try
            {
                cms = CmsUtil.AddSignatureTimestamp(cms, new ClienteDeSello(sellar, peticion.Hash), opciones.DigestAlgorithm);
                conSello = true;
            }
#pragma warning disable CA1031 // El sello es opcional: cualquier fallo deja la firma en B-B y Core lo indica.
            catch (Exception)
#pragma warning restore CA1031
            {
                conSello = false;
            }
        }
        var firmado = PdfSigner.CompleteExternalSignature(preparada, cms);
        File.WriteAllBytes(peticion.RutaDestino, firmado);
        return new ResultadoDeFirmaPdf(preparada.FieldName, conSello);
    }

    private static string NombreDeCampoNuevo() =>
        "FIRMATH_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N")[..6];

    private static HashAlgorithmName Hash(AlgoritmoHash hash) => hash switch
    {
        AlgoritmoHash.Sha384 => HashAlgorithmName.SHA384,
        AlgoritmoHash.Sha512 => HashAlgorithmName.SHA512,
        _ => HashAlgorithmName.SHA256,
    };

    private static T Traducir<T>(Func<T> operacion, string? contrasena)
    {
        try
        {
            return operacion();
        }
        catch (PdfPasswordException ex)
        {
            throw new PdfEngineException(contrasena is null ? FalloPdf.Protegido : FalloPdf.ContrasenaIncorrecta, ex);
        }
        catch (PdfParseException ex)
        {
            throw new PdfEngineException(FalloPdf.Ilegible, ex);
        }
        catch (PdfException ex)
        {
            throw new PdfEngineException(FalloPdf.Danado, ex);
        }
    }

    private sealed class ClienteDeSello(SelloDeTiempoExterno sellar, AlgoritmoHash hash) : ITimestampClient
    {
        public byte[] GetTimestampToken(byte[] hashValue, HashAlgorithmName hashAlgorithm) => sellar(hashValue, hash);
    }
}
