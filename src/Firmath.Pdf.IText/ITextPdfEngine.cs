// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;
using System.Reflection;
using System.Text;

using Firmath.Core.Pdf;

using iText.Commons.Exceptions;
using iText.Forms;
using iText.Forms.Fields;
using iText.Forms.Form.Element;
using iText.IO.Image;
using iText.Kernel.Exceptions;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Signatures;

namespace Firmath.Pdf.IText;

/// <summary>
/// Motor PDF basado en iText 9.8 (ADR 0001, respaldo de miPDFlib). Firma con <see cref="PdfSigner.SignExternalContainer"/>
/// para que el CMS lo construya el llamador. Solo da hechos: las reglas de FIRMATH viven en Core.
/// Ningún tipo de iText aparece en su superficie pública (ADR 0003).
/// </summary>
public sealed partial class ITextPdfEngine : IPdfEngine
{
    private const int ReservaSinSello = 16 * 1024;
    private const int ReservaConSello = 32 * 1024;

    /// <summary>Campo privado <c>crypto</c> del escritor de iText (<see cref="MakeEncryptDictionaryIndirect"/>); null si iText lo renombró.</summary>
    private static readonly FieldInfo? CryptoField = typeof(PdfWriter).GetField("crypto", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>
    /// iText registra los valores por defecto de su contenedor (DIContainer) con <c>Assembly.Load("iText.Layout")</c> y
    /// <c>Assembly.Load("iText.Forms")</c>, y los ensamblados se llaman <c>itext.layout</c> e <c>itext.forms</c>. En
    /// Windows funciona; en Android esa carga falla (iText se traga el error) y la firma visible caía con
    /// NullReferenceException, que FIRMATH mostraba como «PDF dañado». Se registran aquí, por referencia directa.
    /// </summary>
    static ITextPdfEngine()
    {
        _ = new iText.Kernel.Utils.RegisterDefaultDiContainer();
        _ = new iText.Layout.Utils.RegisterDefaultDiContainer();
        _ = new iText.Forms.Util.RegisterDefaultDiContainer();
    }

    public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null)
    {
        var bytes = LeerArchivo(ruta);
        if (!TerminaEnUnaRevision(bytes)) return AbrirReparado(bytes, contrasenaPdf, null);
        try
        {
            return Traducir(bytes, contrasenaPdf, () => Leer(bytes, contrasenaPdf, reparadoAntes: false));
        }
        catch (PdfEngineException ex) when (ex.Fallo == FalloPdf.Danado)
        {
            return AbrirReparado(bytes, contrasenaPdf, ex);
        }
    }

    /// <summary>
    /// miPDFlib reconstruye en silencio un PDF dañado (p. ej. truncado) y lo marca como reparado. iText, en cambio, o
    /// falla sin trailer o, si el archivo no termina en <c>%%EOF</c>, abre en silencio una revisión anterior (un PDF
    /// firmado y truncado parecería un PDF sin firmas). Para dar el mismo hecho, se añade un trailer mínimo sin
    /// <c>startxref</c>, iText reconstruye la xref y el resultado lleva Reparado = true.
    /// </summary>
    private static DocumentoPdf AbrirReparado(byte[] bytes, string? contrasenaPdf, PdfEngineException? original)
    {
        var reparable = ConTrailerReconstruido(bytes) ?? throw original ?? new PdfEngineException(FalloPdf.Danado);
        try
        {
            return Traducir(reparable, contrasenaPdf, () => Leer(reparable, contrasenaPdf, reparadoAntes: true));
        }
        catch (PdfEngineException ex) when (ex.Fallo is FalloPdf.Danado or FalloPdf.Ilegible)
        {
            throw original ?? ex;
        }
    }

    /// <summary>
    /// El archivo acaba en un <c>%%EOF</c>: detrás solo puede haber bytes sueltos, no estructura PDF (objetos, xref,
    /// trailer) que iText ignoraría.
    /// </summary>
    private static bool TerminaEnUnaRevision(byte[] bytes)
    {
        int eof = bytes.AsSpan().LastIndexOf("%%EOF"u8);
        if (eof < 0) return !PareceUnPdf(bytes);
        var cola = Encoding.Latin1.GetString(bytes, eof + 5, bytes.Length - eof - 5);
        return !EstructuraRegex().IsMatch(cola);
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"\bobj\b|\bxref\b|\btrailer\b|\bstartxref\b|<<")]
    private static partial System.Text.RegularExpressions.Regex EstructuraRegex();

    private static DocumentoPdf Leer(byte[] bytes, string? contrasenaPdf, bool reparadoAntes)
    {
        using var lector = Lector(bytes, contrasenaPdf);
        using var pdf = new PdfDocument(lector);
        var paginas = new List<PaginaPdf>(pdf.GetNumberOfPages());
        for (int i = 1; i <= pdf.GetNumberOfPages(); i++)
        {
            var p = pdf.GetPage(i);
            paginas.Add(new PaginaPdf(i, Caja(p.GetMediaBox()), Caja(p.GetCropBox()), p.GetRotation()));
        }
        bool reparado = reparadoAntes || lector.HasRebuiltXref();
        return new DocumentoPdf(paginas, Campos(pdf), DocMdp(pdf))
        {
            Cifrado = lector.IsEncrypted(),
            Reparado = reparado,
            Revisiones = reparado ? [] : RevisionesIText.Leer(bytes, contrasenaPdf),
        };
    }

    /// <summary>
    /// Copia del PDF con un trailer mínimo al final (/Root = el objeto con /Type /Catalog) para que iText reconstruya la
    /// xref. Null si no se encuentra el catálogo.
    /// </summary>
    private static byte[]? ConTrailerReconstruido(byte[] bytes)
    {
        var texto = Encoding.Latin1.GetString(bytes);
        var catalogo = CatalogoRegex().Matches(texto).LastOrDefault();
        if (catalogo is null) return null;
        int mayor = ObjetoRegex().Matches(texto).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).DefaultIfEmpty(0).Max();
        var trailer = $"\ntrailer\n<< /Size {mayor + 1} /Root {catalogo.Groups[1].Value} {catalogo.Groups[2].Value} R >>\n";
        return [.. bytes, .. Encoding.Latin1.GetBytes(trailer)];
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"(\d+)\s+(\d+)\s+obj\s*<<(?:(?!endobj).)*?/Type\s*/Catalog\b", System.Text.RegularExpressions.RegexOptions.Singleline)]
    private static partial System.Text.RegularExpressions.Regex CatalogoRegex();

    [System.Text.RegularExpressions.GeneratedRegex(@"(?<![\d])(\d+)\s+\d+\s+obj\b")]
    private static partial System.Text.RegularExpressions.Regex ObjetoRegex();

    public FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null)
    {
        var bytes = LeerArchivo(ruta);
        return Traducir(bytes, contrasenaPdf, () =>
        {
            using var pdf = new PdfDocument(Lector(bytes, contrasenaPdf));
            var util = new SignatureUtil(pdf);
            if (!util.GetSignatureNames().Contains(campo))
                throw new ArgumentException($"No hay un campo de firma firmado «{campo}».", nameof(campo));
            var firma = util.GetSignature(campo);
            var rango = firma.GetByteRange()?.ToLongArray() ?? [];
            return new FirmaPdfLeida(rango, ContenidoEntreLosTramos(bytes, rango), firma.GetSubFilter()?.GetValue() ?? "")
            {
                HoraDeclarada = FechaPdf(firma.GetDate()?.ToUnicodeString()),
            };
        });
    }

    public ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion)
    {
        ArgumentNullException.ThrowIfNull(peticion);
        var original = LeerArchivo(peticion.RutaOrigen);
        var nombre = NombreDeCampoNuevo();
        var reserva = peticion.SellarTiempo is null ? ReservaSinSello : ReservaConSello;
        var contenedor = new ContenedorExterno(peticion, reserva);

        var propiedades = new SignerProperties().SetFieldName(nombre);
        if (peticion.HoraDeclarada is { } hora) propiedades.SetClaimedSignDate(hora.LocalDateTime);
        if (peticion.Colocacion is { } colocacion)
        {
            var r = colocacion.Rectangulo;
            propiedades.SetPageNumber(colocacion.Pagina)
                .SetPageRect(new Rectangle((float)r.Izquierda, (float)r.Abajo, (float)r.Ancho, (float)r.Alto));
            if (peticion.AparienciaPng is { } png)
                propiedades.SetSignatureAppearance(new SignatureFieldAppearance(SignerProperties.IGNORED_ID).SetContent(ImageDataFactory.Create(png)));
        }
        else
        {
            propiedades.SetPageNumber(1); // invisible: sin rectángulo
        }

        // Un original reparado no admite el modo incremental de iText («Append mode requires a document without errors»):
        // si se pide, se reescribe completo (sin modo incremental) a partir de la estructura reconstruida.
        var (origen, reescribir) = peticion.ReescribirSiEstaReparado ? ParaReescribir(original, peticion.ContrasenaPdf) : (original, false);
        var estampado = reescribir ? new StampingProperties() : new StampingProperties().UseAppendMode();
        var salida = new MemoryStream();
        Traducir(origen, peticion.ContrasenaPdf, () =>
        {
            var firmante = new PdfSigner(Lector(origen, peticion.ContrasenaPdf), salida, estampado);
            firmante.SetSignerProperties(propiedades);
            if (!reescribir) MakeEncryptDictionaryIndirect(firmante.GetDocument());
            firmante.SignExternalContainer(contenedor, reserva);
            return true;
        });
        File.WriteAllBytes(peticion.RutaDestino, salida.ToArray());
        return new ResultadoDeFirmaPdf(nombre, contenedor.ConSello);
    }

    /// <summary>
    /// Un PDF cifrado cuyo <c>/Encrypt</c> es un diccionario directo en el trailer (lo escriben herramientas como MuPDF o
    /// PyMuPDF) deja, al firmarlo en modo incremental, una referencia <c>/Encrypt N 0 R</c> a un objeto que iText no
    /// escribe. El lector no puede descifrar entonces las cadenas nuevas (<c>/T</c>, <c>/M</c>, <c>/Reason</c>…) y el
    /// nombre del campo vuelve cifrado. Aquí el diccionario se convierte en objeto indirecto dentro de la misma revisión
    /// de la firma. Si <c>/Encrypt</c> ya es indirecto o el PDF no está cifrado, no hace nada. Lee el campo privado
    /// <c>crypto</c> del escritor porque iText no lo expone: si una versión futura lo renombra, la búsqueda da null y la
    /// firma sigue como antes, sin fallar.
    /// </summary>
    private static void MakeEncryptDictionaryIndirect(PdfDocument document)
    {
        if (CryptoField is null || document.GetReader()?.IsEncrypted() != true) return;
        var writer = document.GetWriter();
        var encryption = CryptoField.GetValue(writer) as PdfEncryption;
        var encryptDictionary = encryption?.GetPdfObject();
        if (encryptDictionary is null || encryptDictionary.GetIndirectReference() is not null) return;
        // El diccionario se vuelca sin cifrar (sus /O, /U, /OE y /UE ya son hashes y claves). El escritor se desengancha
        // del cifrado solo mientras se vuelca y luego recupera el suyo para cifrar las cadenas nuevas de la firma.
        CryptoField.SetValue(writer, null);
        try
        {
            encryptDictionary.MakeIndirect(document);
            encryptDictionary.Flush();
        }
        finally
        {
            CryptoField.SetValue(writer, encryption);
        }
    }

    /// <summary>
    /// Los bytes desde los que se firma y si hay que reescribir: si el original se repara al abrirlo (como en
    /// <see cref="Abrir"/>), los bytes reparables y true; si no, el original y false (firma incremental).
    /// </summary>
    private static (byte[] Bytes, bool Reescribir) ParaReescribir(byte[] original, string? contrasena)
    {
        if (!TerminaEnUnaRevision(original)) return (ConTrailerReconstruido(original) ?? original, true);
        try
        {
            return (original, Traducir(original, contrasena, () =>
            {
                using var lector = Lector(original, contrasena);
                using var pdf = new PdfDocument(lector);
                return lector.HasRebuiltXref();
            }));
        }
        catch (PdfEngineException ex) when (ex.Fallo == FalloPdf.Danado && ConTrailerReconstruido(original) is not null)
        {
            return (ConTrailerReconstruido(original)!, true);
        }
    }

    /// <summary>
    /// Abre con la contraseña dada. <c>SetUnethicalReading</c> deja modificar (firmar) un PDF abierto con la contraseña de
    /// usuario: iText pediría la de propietario y miPDFlib no, y el contrato es el de miPDFlib.
    /// </summary>
    private static PdfReader Lector(byte[] bytes, string? contrasena)
    {
        var propiedades = new ReaderProperties();
        if (!string.IsNullOrEmpty(contrasena)) propiedades.SetPassword(Encoding.UTF8.GetBytes(contrasena));
        return new PdfReader(new MemoryStream(bytes, writable: false), propiedades).SetUnethicalReading(true);
    }

    internal static PdfReader LectorDe(byte[] bytes, string? contrasena) => Lector(bytes, contrasena);

    private static byte[] LeerArchivo(string ruta) => File.ReadAllBytes(ruta);

    private static List<CampoDeFirmaPdf> Campos(PdfDocument pdf)
    {
        var campos = new List<CampoDeFirmaPdf>();
        var formulario = PdfAcroForm.GetAcroForm(pdf, false);
        if (formulario is null) return campos;
        foreach (var (nombre, campo) in formulario.GetAllFormFields())
        {
            if (!PdfName.Sig.Equals(campo.GetFormType())) continue;
            bool firmado = campo.GetValue() is PdfDictionary;
            var widget = campo.GetWidgets().FirstOrDefault();
            var rect = widget?.GetPdfObject().GetAsArray(PdfName.Rect) is { } a && a.Size() == 4 ? Caja(a) : (CajaPdf?)null;
            int pagina = widget is null || rect is not { Vacia: false } ? 0 : PaginaDelWidget(pdf, widget.GetPdfObject());
            campos.Add(new CampoDeFirmaPdf(nombre, pagina, pagina > 0 ? rect : null, firmado));
        }
        return campos;
    }

    /// <summary>La página del widget por su /P y, si falta, buscándolo en las /Annots de cada página (como la demo).</summary>
    private static int PaginaDelWidget(PdfDocument pdf, PdfDictionary widget)
    {
        if (widget.GetAsDictionary(PdfName.P) is { } p)
        {
            int n = pdf.GetPageNumber(p);
            if (n > 0) return n;
        }
        var referencia = widget.GetIndirectReference();
        for (int i = 1; i <= pdf.GetNumberOfPages(); i++)
        {
            var anotaciones = pdf.GetPage(i).GetPdfObject().GetAsArray(PdfName.Annots);
            for (int j = 0; anotaciones is not null && j < anotaciones.Size(); j++)
            {
                var a = anotaciones.Get(j, false);
                if (ReferenceEquals(a, widget) || (referencia is not null && a is PdfIndirectReference r && r.GetObjNumber() == referencia.GetObjNumber()))
                    return i;
                if (anotaciones.GetAsDictionary(j) is { } d && ReferenceEquals(d, widget)) return i;
            }
        }
        return 0;
    }

    /// <summary>/Root /Perms /DocMDP → /Reference[i] con /TransformMethod /DocMDP → /TransformParams /P (por defecto 2).</summary>
    private static NivelDocMdp DocMdp(PdfDocument pdf)
    {
        var referencias = pdf.GetCatalog().GetPdfObject().GetAsDictionary(PdfName.Perms)?.GetAsDictionary(PdfName.DocMDP)?.GetAsArray(PdfName.Reference);
        for (int i = 0; referencias is not null && i < referencias.Size(); i++)
        {
            var r = referencias.GetAsDictionary(i);
            if (r is null || !PdfName.DocMDP.Equals(r.GetAsName(PdfName.TransformMethod))) continue;
            return r.GetAsDictionary(PdfName.TransformParams)?.GetAsNumber(PdfName.P)?.IntValue() switch
            {
                1 => NivelDocMdp.SinCambios,
                3 => NivelDocMdp.RellenarFormulariosYAnotar,
                _ => NivelDocMdp.RellenarFormularios,
            };
        }
        return NivelDocMdp.SinCertificacion;
    }

    private static CajaPdf Caja(Rectangle r) =>
        new(Math.Min(r.GetLeft(), r.GetRight()), Math.Min(r.GetBottom(), r.GetTop()), Math.Max(r.GetLeft(), r.GetRight()), Math.Max(r.GetBottom(), r.GetTop()));

    private static CajaPdf Caja(PdfArray a)
    {
        double x1 = a.GetAsNumber(0)?.DoubleValue() ?? 0, y1 = a.GetAsNumber(1)?.DoubleValue() ?? 0;
        double x2 = a.GetAsNumber(2)?.DoubleValue() ?? 0, y2 = a.GetAsNumber(3)?.DoubleValue() ?? 0;
        return new(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));
    }

    /// <summary>
    /// Copia sin cifrado: el lector abre con la contraseña y el escritor, sin cifrado, la vuelca a memoria.
    /// Nada toca el disco.
    /// </summary>
    public byte[] DecryptToMemory(string path, string pdfPassword)
    {
        var bytes = LeerArchivo(path);
        return Traducir(bytes, pdfPassword, () =>
        {
            using var reader = Lector(bytes, pdfPassword);
            using var copy = new MemoryStream();
            using var document = new PdfDocument(reader, new PdfWriter(copy));
            document.Close();
            return copy.ToArray();
        });
    }

    /// <summary>
    /// /Contents se lee del propio archivo, en el hueco entre los dos tramos del /ByteRange: no se cifra aunque el PDF
    /// esté cifrado (igual que en miPDFlib).
    /// </summary>
    private static byte[] ContenidoEntreLosTramos(byte[] pdf, long[] rango)
    {
        if (rango.Length != 4) return [];
        long inicio = rango[0] + rango[1], fin = rango[2];
        if (inicio < 0 || fin > pdf.Length || fin - inicio < 2 || pdf[inicio] != (byte)'<' || pdf[fin - 1] != (byte)'>') return [];
        var hex = Encoding.Latin1.GetString(pdf, (int)inicio + 1, (int)(fin - inicio - 2));
        hex = string.Concat(hex.Where(Uri.IsHexDigit));
        if (hex.Length % 2 == 1) hex += "0";
        return Convert.FromHexString(hex);
    }

    /// <summary>Fecha PDF «D:AAAAMMDDHHmmSS+HH'mm'» (las partes finales son opcionales). Null si no se entiende.</summary>
    internal static DateTimeOffset? FechaPdf(string? texto)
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

    private static string NombreDeCampoNuevo() =>
        "FIRMATH_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N")[..6];

    /// <summary>Traduce las excepciones de iText a <see cref="FalloPdf"/>; las de Core (<see cref="PdfEngineException"/>) pasan tal cual.</summary>
    private static T Traducir<T>(byte[] bytes, string? contrasena, Func<T> operacion)
    {
        try
        {
            return operacion();
        }
        catch (Exception ex) when (Interna<PdfEngineException>(ex) is { } propia && !ReferenceEquals(propia, ex))
        {
            throw propia;
        }
        catch (Exception ex) when (Interna<BadPasswordException>(ex) is not null)
        {
            throw new PdfEngineException(contrasena is null ? FalloPdf.Protegido : FalloPdf.ContrasenaIncorrecta, ex);
        }
        catch (Exception ex) when (ex is ITextException or InvalidOperationException or NullReferenceException or IndexOutOfRangeException or FormatException)
        {
            throw new PdfEngineException(PareceUnPdf(bytes) ? FalloPdf.Danado : FalloPdf.Ilegible, ex);
        }
    }

    private static TExcepcion? Interna<TExcepcion>(Exception? ex) where TExcepcion : Exception
    {
        for (; ex is not null; ex = ex.InnerException)
            if (ex is TExcepcion buscada) return buscada;
        return null;
    }

    private static bool PareceUnPdf(byte[] bytes) =>
        bytes.AsSpan(0, Math.Min(bytes.Length, 1024)).IndexOf("%PDF-"u8) >= 0;
}
