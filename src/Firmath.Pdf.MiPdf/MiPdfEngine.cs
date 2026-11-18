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

    public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) => Traducir(() =>
    {
        using var doc = PdfDocument.Open(ruta, contrasenaPdf);
        var paginas = doc.Pages.ToList(); // la contraseña se comprueba al tocar el contenido
        var resultado = new List<PaginaPdf>(paginas.Count);
        for (int i = 0; i < paginas.Count; i++)
            resultado.Add(new PaginaPdf(i + 1, Caja(paginas[i].MediaBox), Caja(paginas[i].CropBox), paginas[i].Rotation));
        return new DocumentoPdf(resultado, Campos(doc, paginas), DocMdp(doc))
        {
            Cifrado = doc.IsEncrypted,
            Reparado = doc.WasRepaired,
        };
    }, contrasenaPdf);

    private static List<CampoDeFirmaPdf> Campos(PdfDocument doc, List<PdfPage> paginas)
    {
        var campos = new List<CampoDeFirmaPdf>();
        var formulario = doc.GetForm();
        if (formulario is null) return campos;
        foreach (var f in formulario.Fields.OfType<global::MiPdf.Forms.PdfSignatureField>())
        {
            var w = f.Widgets.Count > 0 ? f.Widgets[0] : null;
            if (w is null || w.Rect.Width <= 0 || w.Rect.Height <= 0)
            {
                campos.Add(new CampoDeFirmaPdf(f.FullName, 0, null, f.IsSigned));
                continue;
            }
            int pagina = w.Page is null ? 0 : paginas.FindIndex(p => ReferenceEquals(p.Dictionary, w.Page.Dictionary) || p.Reference.Equals(w.Page.Reference)) + 1;
            campos.Add(new CampoDeFirmaPdf(f.FullName, pagina, pagina > 0 ? Caja(w.Rect) : null, f.IsSigned));
        }
        return campos;
    }

    /// <summary>/Root /Perms /DocMDP → /Reference[i] con /TransformMethod /DocMDP → /TransformParams /P (por defecto 2).</summary>
    private static NivelDocMdp DocMdp(PdfDocument doc)
    {
        var firma = doc.Catalog.GetDictionary("Perms")?.GetDictionary("DocMDP");
        var referencias = firma?.GetArray("Reference");
        if (referencias is null) return NivelDocMdp.SinCertificacion;
        for (int i = 0; i < referencias.Count; i++)
        {
            var r = referencias.GetDictionary(i);
            if (r is null || r.GetName("TransformMethod")?.Value != "DocMDP") continue;
            return r.GetDictionary("TransformParams")?.GetInt("P", 2) switch
            {
                1 => NivelDocMdp.SinCambios,
                3 => NivelDocMdp.RellenarFormulariosYAnotar,
                _ => NivelDocMdp.RellenarFormularios,
            };
        }
        return NivelDocMdp.SinCertificacion;
    }

    private static CajaPdf Caja(PdfRectangle r) =>
        new(Math.Min(r.Left, r.Right), Math.Min(r.Bottom, r.Top), Math.Max(r.Left, r.Right), Math.Max(r.Bottom, r.Top));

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
        byte[] firmado;
        try
        {
            firmado = PdfSigner.CompleteExternalSignature(preparada, cms);
        }
        catch (PdfException ex)
        {
            throw new PdfEngineException(FalloPdf.FirmaNoCabe, ex);
        }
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
