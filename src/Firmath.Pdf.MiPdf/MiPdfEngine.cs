// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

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
public sealed partial class MiPdfEngine : IPdfEngine
{
    private const int ReservaSinSello = 16 * 1024;
    private const int ReservaConSello = 32 * 1024;

    public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) => Traducir(() =>
    {
        var bytes = File.ReadAllBytes(ruta);
        using var doc = PdfDocument.Open(bytes, contrasenaPdf);
        var paginas = doc.Pages.ToList(); // la contraseña se comprueba al tocar el contenido
        var resultado = new List<PaginaPdf>(paginas.Count);
        for (int i = 0; i < paginas.Count; i++)
            resultado.Add(new PaginaPdf(i + 1, Caja(paginas[i].MediaBox), Caja(paginas[i].CropBox), paginas[i].Rotation));
        return new DocumentoPdf(resultado, Campos(doc, paginas), DocMdp(doc))
        {
            Cifrado = doc.IsEncrypted,
            Reparado = doc.WasRepaired,
            Revisiones = doc.WasRepaired ? [] : Revisiones(bytes, contrasenaPdf),
        };
    }, contrasenaPdf);

    /// <inheritdoc />
    public byte[] DecryptToMemory(string path, string pdfPassword) => Traducir(() =>
    {
        using var doc = PdfDocument.Open(File.ReadAllBytes(path), pdfPassword);
        _ = doc.PageCount; // la contraseña se comprueba al tocar el contenido
        // Se abrió con la contraseña de usuario: sin esto miPDFlib exige la de propietario para quitar el cifrado. La copia
        // solo sirve para dibujar páginas en memoria, así que no se hace nada con los permisos del PDF original.
        doc.IgnorePermissions = true;
        doc.RemoveEncryption();
        using var copia = new MemoryStream();
        doc.Save(copia);
        return copia.ToArray();
    }, pdfPassword);

    public FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null) => Traducir(() =>
    {
        var bytes = File.ReadAllBytes(ruta);
        using var doc = PdfDocument.Open(bytes, contrasenaPdf);
        _ = doc.PageCount; // la contraseña se comprueba al tocar el contenido
        var firma = doc.GetForm()?.Fields.OfType<global::MiPdf.Forms.PdfSignatureField>().FirstOrDefault(f => f.FullName == campo)
            ?? throw new ArgumentException($"No hay un campo de firma «{campo}».", nameof(campo));
        var dic = firma.SignatureDictionary ?? throw new ArgumentException($"El campo «{campo}» no está firmado.", nameof(campo));
        var br = dic.GetArray("ByteRange");
        var rango = new List<long>();
        for (int i = 0; br is not null && i < br.Count; i++) rango.Add((long)br.GetDouble(i, -1));
        return new FirmaPdfLeida(rango, ContenidoEntreLosTramos(bytes, rango), dic.GetName("SubFilter")?.Value ?? "")
        {
            HoraDeclarada = FechaPdf(dic.GetText("M")),
        };
    }, contrasenaPdf);

    /// <summary>
    /// /Contents se lee del propio archivo, en el hueco entre los dos tramos del /ByteRange: no se cifra aunque el PDF
    /// esté cifrado, así que no se pasa por el descifrado de cadenas de la biblioteca.
    /// </summary>
    private static byte[] ContenidoEntreLosTramos(byte[] pdf, List<long> rango)
    {
        if (rango.Count != 4) return [];
        long inicio = rango[0] + rango[1], fin = rango[2];
        if (inicio < 0 || fin > pdf.Length || fin - inicio < 2 || pdf[inicio] != (byte)'<' || pdf[fin - 1] != (byte)'>') return [];
        var hex = System.Text.Encoding.Latin1.GetString(pdf, (int)inicio + 1, (int)(fin - inicio - 2));
        hex = string.Concat(hex.Where(Uri.IsHexDigit));
        if (hex.Length % 2 == 1) hex += "0";
        return Convert.FromHexString(hex);
    }

    /// <summary>Fecha PDF «D:AAAAMMDDHHmmSS+HH'mm'» (las partes finales son opcionales). Null si no se entiende.</summary>
    private static DateTimeOffset? FechaPdf(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var m = FechaPdfRegex().Match(texto);
        if (!m.Success) return null;
        int Parte(string nombre, int porDefecto) => m.Groups[nombre].Success ? int.Parse(m.Groups[nombre].Value, CultureInfo.InvariantCulture) : porDefecto;
        var desfase = TimeSpan.Zero;
        if (m.Groups["z"].Value is "+" or "-")
        {
            desfase = new TimeSpan(Parte("zh", 0), Parte("zm", 0), 0);
            if (m.Groups["z"].Value == "-") desfase = -desfase;
        }
        try
        {
            return new DateTimeOffset(Parte("a", 1), Parte("mes", 1), Parte("d", 1), Parte("h", 0), Parte("min", 0), Parte("s", 0), desfase);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^(D:)?(?<a>\d{4})(?<mes>\d{2})?(?<d>\d{2})?(?<h>\d{2})?(?<min>\d{2})?(?<s>\d{2})?(?<z>[Zz+\-])?(?<zh>\d{2})?'?(?<zm>\d{2})?'?")]
    private static partial System.Text.RegularExpressions.Regex FechaPdfRegex();

    /// <summary>
    /// miPDFlib no ofrece la lista de revisiones: se deduce validando cada prefijo del archivo que termina en un
    /// <c>%%EOF</c> y comparando, entre prefijos consecutivos, los cambios que ve la primera firma (nota del motor, §1.6).
    /// </summary>
    private static List<RevisionPdf> Revisiones(byte[] pdf, string? contrasena)
    {
        var fines = FinesDeRevision(pdf);
        var revisiones = new List<RevisionPdf>(fines.Count);
        IReadOnlyList<SignatureValidationResult> anterior = [];
        long finAnterior = 0;
        foreach (var fin in fines)
        {
            var actual = Validar(fin == pdf.Length ? pdf : pdf[..(int)fin], contrasena);
            var nueva = actual.FirstOrDefault(f => f.SignedRevisionLength > finAnterior && f.SignedRevisionLength <= fin);
            revisiones.Add(new RevisionPdf(revisiones.Count + 1, fin, Clasificar(anterior, actual, nueva)));
            anterior = actual;
            finAnterior = fin;
        }
        return revisiones;
    }

    private static TipoDeRevision Clasificar(
        IReadOnlyList<SignatureValidationResult> anterior, IReadOnlyList<SignatureValidationResult> actual, SignatureValidationResult? nueva)
    {
        TipoDeRevision? tipoDeLaNueva = nueva is null ? null : nueva.IsDocumentTimestamp ? TipoDeRevision.SelloDeDocumento : TipoDeRevision.Firma;
        if (anterior.Count == 0) return tipoDeLaNueva ?? TipoDeRevision.Original;

        var primera = anterior[0];
        var ahora = actual.FirstOrDefault(f => f.FieldName == primera.FieldName);
        if (ahora is null) return TipoDeRevision.Otro; // la firma desapareció del documento

        var cambios = ahora.ChangesAfterSigning.Select(c => c.Kind).ToList();
        foreach (var previo in primera.ChangesAfterSigning) cambios.Remove(previo.Kind);

        // miPDFlib actualiza la estructura lógica (etiquetas) al añadir una firma a un PDF etiquetado: ese cambio solo
        // se admite si la misma revisión trae una firma o sello nuevo. Una revisión que solo cambia la estructura es Otro.
        var noPermitidos = cambios.Where(k => k is not (DocumentChangeKind.Signature or DocumentChangeKind.DocumentTimestamp or DocumentChangeKind.ValidationData)
                                              && !(k == DocumentChangeKind.Structure && tipoDeLaNueva is not null)).ToList();
        if (noPermitidos.Count > 0)
            return noPermitidos.TrueForAll(k => k == DocumentChangeKind.Metadata) ? TipoDeRevision.Metadatos : TipoDeRevision.Otro;
        if (tipoDeLaNueva is { } t) return t;
        if (cambios.Contains(DocumentChangeKind.ValidationData)) return TipoDeRevision.Dss;
        if (cambios.Contains(DocumentChangeKind.DocumentTimestamp)) return TipoDeRevision.SelloDeDocumento;
        if (cambios.Contains(DocumentChangeKind.Signature)) return TipoDeRevision.Firma;
        return TipoDeRevision.Otro;
    }

    private static IReadOnlyList<SignatureValidationResult> Validar(byte[] prefijo, string? contrasena)
    {
        try
        {
            return PdfSignatureValidator.Validate(prefijo, null, contrasena);
        }
        catch (PdfException)
        {
            return []; // un prefijo que no es un PDF completo (p. ej. la primera parte de un linealizado)
        }
    }

    /// <summary>
    /// El final de cada revisión: tras cada <c>startxref N %%EOF</c> (y su fin de línea). Exigir el <c>startxref</c>
    /// evita contar un <c>%%EOF</c> que aparezca dentro de un flujo. La última revisión llega hasta el final del archivo.
    /// </summary>
    private static List<long> FinesDeRevision(byte[] pdf)
    {
        var texto = System.Text.Encoding.Latin1.GetString(pdf);
        var fines = FinDeRevision().Matches(texto).Select(m => (long)(m.Index + m.Length)).ToList();
        if (fines.Count == 0 || fines[^1] != pdf.Length)
        {
            if (fines.Count > 0) fines.RemoveAt(fines.Count - 1);
            fines.Add(pdf.Length);
        }
        return fines;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"startxref\s+\d+\s+%%EOF(\r\n|\r|\n)?")]
    private static partial System.Text.RegularExpressions.Regex FinDeRevision();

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
            SigningTime = peticion.HoraDeclarada,

            // miPDFlib guarda completo un documento reparado antes de firmarlo (y se niega si ya tiene firmas).
            RepairDamagedDocument = peticion.ReescribirSiEstaReparado,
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
