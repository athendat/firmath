// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Formats.Asn1;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using MiPdf;
using MiPdf.Forms;
using MiPdf.Signatures;

namespace MiPdfEval;

public enum TipoClave { Rsa2048, P256, P384 }

/// <summary>Carpeta temporal por prueba, certificados autofirmados, PDF mínimos escritos a mano y PNG.</summary>
public sealed class Entorno : IDisposable
{
    public string Carpeta { get; } = Path.Combine(Path.GetTempPath(), "mipdflib-eval", Guid.NewGuid().ToString("N"));
    public const string Marcador = "MARCADOR-ORIGINAL";

    public Entorno() => Directory.CreateDirectory(Carpeta);
    public string Ruta(string nombre) => Path.Combine(Carpeta, nombre);
    public void Dispose() { try { Directory.Delete(Carpeta, true); } catch (IOException) { } }

    /// <summary>Certificado autofirmado con clave privada, pasado por PKCS#12 como haría la app (igual que Ayudas.cs de la demo).</summary>
    public static X509Certificate2 Certificado(TipoClave tipo = TipoClave.Rsa2048, string cn = "Prueba FIRMATH")
    {
        const string clave = "clave-de-prueba";
        CertificateRequest req;
        AsymmetricAlgorithm k;
        var dn = $"CN={cn}, O=Pruebas FIRMATH, C=CU";
        switch (tipo)
        {
            case TipoClave.P256: { var e = ECDsa.Create(ECCurve.NamedCurves.nistP256); k = e; req = new CertificateRequest(dn, e, HashAlgorithmName.SHA256); break; }
            case TipoClave.P384: { var e = ECDsa.Create(ECCurve.NamedCurves.nistP384); k = e; req = new CertificateRequest(dn, e, HashAlgorithmName.SHA384); break; }
            default: { var r = RSA.Create(2048); k = r; req = new CertificateRequest(dn, r, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); break; }
        }
        using (k)
        {
            req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, true));
            using var c = req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(1));
            return X509CertificateLoader.LoadPkcs12(c.Export(X509ContentType.Pfx, clave), clave, X509KeyStorageFlags.EphemeralKeySet);
        }
    }

    public static X509Certificate2 Publico(X509Certificate2 c) => X509CertificateLoader.LoadCertificate(c.RawData);

    /// <summary>Hash según la clave: P-384 → SHA-384, P-521 → SHA-512; RSA y P-256 → SHA-256. miPDFlib no lo elige solo.</summary>
    public static HashAlgorithmName HashSegunClave(X509Certificate2 c)
    {
        using var ec = c.GetECDsaPublicKey();
        return ec?.KeySize switch { 384 => HashAlgorithmName.SHA384, 521 => HashAlgorithmName.SHA512, _ => HashAlgorithmName.SHA256 };
    }

    /// <summary>
    /// PDF 1.7 mínimo escrito a mano (sin miPDFlib ni iText): xref clásica, Helvetica, título <see cref="Marcador"/> en /Info
    /// y un texto en cada página. Opcionalmente /Rotate y un /CropBox distinto del /MediaBox (612×792).
    /// </summary>
    public static byte[] PdfMinimo(int paginas = 2, int rotacion = 0, (double X1, double Y1, double X2, double Y2)? cropBox = null)
    {
        var objetos = new List<string>();
        // 1 catálogo, 2 páginas, 3 fuente, 4 info; después, por página: página y contenido.
        var kids = string.Join(" ", Enumerable.Range(0, paginas).Select(i => $"{5 + 2 * i} 0 R"));
        objetos.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objetos.Add($"<< /Type /Pages /Kids [{kids}] /Count {paginas} >>");
        objetos.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        objetos.Add($"<< /Title ({Marcador}) /Producer (PDF minimo a mano) >>");
        var inv = CultureInfo.InvariantCulture;
        for (int i = 0; i < paginas; i++)
        {
            var extra = rotacion != 0 ? $" /Rotate {rotacion}" : "";
            if (cropBox is { } cb) extra += string.Format(inv, " /CropBox [{0} {1} {2} {3}]", cb.X1, cb.Y1, cb.X2, cb.Y2);
            objetos.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792]{extra} /Resources << /Font << /F1 3 0 R >> >> /Contents {6 + 2 * i} 0 R >>");
            var contenido = $"BT /F1 18 Tf 72 700 Td (Pagina {i + 1} de prueba de FIRMATH) Tj ET";
            objetos.Add($"<< /Length {contenido.Length} >>\nstream\n{contenido}\nendstream");
        }
        var sb = new StringBuilder("%PDF-1.7\n%âãÏÓ\n");
        var offsets = new List<int>();
        for (int i = 0; i < objetos.Count; i++)
        {
            offsets.Add(Encoding.Latin1.GetByteCount(sb.ToString()));
            sb.Append($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }
        int xref = Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R /Info 4 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(sb.ToString());
    }

    public string Pdf(string nombre = "original.pdf", int paginas = 2, int rotacion = 0, (double, double, double, double)? cropBox = null)
    {
        var ruta = Ruta(nombre);
        File.WriteAllBytes(ruta, PdfMinimo(paginas, rotacion, cropBox));
        return ruta;
    }

    /// <summary>PNG RGBA de 2×1: píxel izquierdo azul opaco, píxel derecho totalmente transparente (sirve para ver la orientación).</summary>
    public static byte[] Png() => Png(2, 1, new byte[] { 0x17, 0x40, 0x7E, 0xFF, 0x17, 0x40, 0x7E, 0x00 });

    public static byte[] Png(int ancho, int alto, byte[] rgba)
    {
        static byte[] Trozo(string tipo, byte[] datos)
        {
            var t = Encoding.ASCII.GetBytes(tipo);
            uint crc = 0xFFFFFFFF;
            foreach (var by in t.Concat(datos))
            {
                crc ^= by;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
            crc ^= 0xFFFFFFFF;
            return BitConverter.GetBytes(datos.Length).Reverse().Concat(t).Concat(datos).Concat(BitConverter.GetBytes(crc).Reverse()).ToArray();
        }
        var ihdr = new byte[13];
        BitConverter.GetBytes(ancho).Reverse().ToArray().CopyTo(ihdr, 0);
        BitConverter.GetBytes(alto).Reverse().ToArray().CopyTo(ihdr, 4);
        ihdr[8] = 8; ihdr[9] = 6;
        var crudo = new List<byte>();
        for (int y = 0; y < alto; y++) { crudo.Add(0); crudo.AddRange(rgba.Skip(y * ancho * 4).Take(ancho * 4)); }
        using var ms = new MemoryStream();
        using (var z = new System.IO.Compression.ZLibStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(crudo.ToArray());
        return new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
            .Concat(Trozo("IHDR", ihdr)).Concat(Trozo("IDAT", ms.ToArray())).Concat(Trozo("IEND", Array.Empty<byte>())).ToArray();
    }
}

/// <summary>
/// Verificador independiente portado de la demo (solo .NET, sin miPDFlib): para cada /ByteRange [a b c d] calcula los bytes
/// firmados [a, a+b) + [c, c+d), decodifica el CMS de /Contents y comprueba la firma con <see cref="SignedCms"/>.
/// Añade el OID del resumen, el algoritmo de firma y los atributos no firmados.
/// </summary>
public static class VerificadorIndependiente
{
    public sealed record Resultado(long[] Rango, bool Integra, bool CubreTodo, string? Error, string[] AtributosFirmados,
                                   string? OidResumen, string? OidFirma, string[] AtributosNoFirmados, SignedCms? Cms);

    public const string OidSigningCertificateV2 = "1.2.840.113549.1.9.16.2.47";
    public const string OidSigningTime = "1.2.840.113549.1.9.5";
    public const string OidSelloDeTiempo = "1.2.840.113549.1.9.16.2.14";
    public const string OidSha256 = "2.16.840.1.101.3.4.2.1";
    public const string OidSha384 = "2.16.840.1.101.3.4.2.2";

    public static List<Resultado> Verificar(byte[] pdf)
    {
        var texto = Encoding.Latin1.GetString(pdf);
        var lista = new List<Resultado>();
        var vistos = new HashSet<string>();
        foreach (Match m in Regex.Matches(texto, @"/ByteRange\s*\[\s*(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s*\]"))
        {
            var r = Enumerable.Range(1, 4).Select(i => long.Parse(m.Groups[i].Value)).ToArray();
            if (!vistos.Add(string.Join(",", r))) continue;
            long a = r[0], b = r[1], c = r[2], d = r[3];
            try
            {
                if (a + b > pdf.Length || c + d > pdf.Length || pdf[a + b] != '<' || pdf[c - 1] != '>') throw new InvalidDataException("ByteRange no apunta a /Contents.");
                var firmado = new byte[b + d];
                Array.Copy(pdf, a, firmado, 0, b);
                Array.Copy(pdf, c, firmado, b, d);
                var hex = texto.Substring((int)(a + b + 1), (int)(c - a - b - 2));
                var der = new AsnReader(Convert.FromHexString(hex), AsnEncodingRules.BER).ReadEncodedValue().ToArray(); // quita el relleno de ceros
                var cms = new SignedCms(new ContentInfo(firmado), detached: true);
                cms.Decode(der);
                cms.CheckSignature(verifySignatureOnly: true);
                var si = cms.SignerInfos[0];
                lista.Add(new Resultado(r, true, c + d == pdf.Length, null,
                    si.SignedAttributes.Cast<CryptographicAttributeObject>().Select(x => x.Oid.Value!).ToArray(),
                    si.DigestAlgorithm.Value, si.SignatureAlgorithm.Value,
                    si.UnsignedAttributes.Cast<CryptographicAttributeObject>().Select(x => x.Oid.Value!).ToArray(), cms));
            }
            catch (Exception ex) { lista.Add(new Resultado(r, false, c + d == pdf.Length, ex.Message, [], null, null, [], null)); }
        }
        return lista;
    }
}

/// <summary>Firma existente vista desde FIRMATH: página (1..n; 0 = invisible) y área con origen arriba a la izquierda.</summary>
public sealed record FirmaExistente(string Campo, int Pagina, RectPdf Area, bool Firmada);

public static class Pdf
{
    /// <summary>Firma con miPDFlib (SignFile, incremental) y devuelve la ruta de destino.</summary>
    public static PdfSigningResult Firmar(string origen, string destino, X509Certificate2 cert, PdfSignatureOptions? o = null)
    {
        o ??= new PdfSignatureOptions();
        o.Reason ??= "Aprobado";
        o.Location ??= "La Habana";
        return PdfSigner.SignFile(origen, destino, cert, o);
    }

    public static GeometriaPagina Geometria(PdfPage p)
    {
        var cb = p.CropBox;
        return new GeometriaPagina(cb.Left, cb.Bottom, cb.Width, cb.Height, p.Rotation);
    }

    /// <summary>Convierte un área del contrato (vista, origen arriba) al rectángulo de miPDFlib (espacio de usuario, origen abajo).</summary>
    public static PdfRectangle AUsuario(PdfPage p, RectPdf area)
    {
        var (x, y, w, h) = Geometria(p).AUsuario(area);
        return PdfRectangle.FromSize(x, y, w, h);
    }

    /// <summary>Lista los campos de firma con página y área en el contrato de FIRMATH (lo que necesita «FirmasExistentes»).</summary>
    public static List<FirmaExistente> FirmasExistentes(string ruta, string? contrasena = null)
    {
        using var doc = PdfDocument.Open(ruta, contrasena);
        var lista = new List<FirmaExistente>();
        var form = doc.GetForm();
        if (form == null) return lista;
        var paginas = doc.Pages.ToList();
        foreach (var f in form.Fields.OfType<PdfSignatureField>())
        {
            var w = f.Widgets.FirstOrDefault();
            if (w == null || w.Rect.Width <= 0 || w.Rect.Height <= 0) { lista.Add(new FirmaExistente(f.FullName, 0, default, f.IsSigned)); continue; }
            int n = w.Page == null ? 0 : paginas.FindIndex(p => ReferenceEquals(p.Dictionary, w.Page.Dictionary) || p.Reference.Equals(w.Page.Reference)) + 1;
            var r = w.Rect;
            var area = n > 0 ? Geometria(paginas[n - 1]).AVista(r.Left, r.Bottom, r.Right, r.Top) : default;
            lista.Add(new FirmaExistente(f.FullName, n, area, f.IsSigned));
        }
        return lista;
    }

    /// <summary>Añade una revisión incremental escrita A MANO (sin miPDFlib) que reemplaza el objeto /Info: cambia el título.</summary>
    public static byte[] AnadirRevisionManual(byte[] pdf, int objInfo = 4)
    {
        var texto = Encoding.Latin1.GetString(pdf);
        var sx = Regex.Matches(texto, @"startxref\s+(\d+)").Last();
        long prev = long.Parse(sx.Groups[1].Value);
        int size = Regex.Matches(texto, @"/Size\s+(\d+)").Select(m => int.Parse(m.Groups[1].Value)).Max();
        var root = Regex.Matches(texto, @"/Root\s+(\d+\s+\d+\s+R)").Last().Groups[1].Value;
        var sb = new StringBuilder();
        if (!texto.EndsWith('\n')) sb.Append('\n');
        int baseOff = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append($"{objInfo} 0 obj\n<< /Title (Titulo cambiado despues) >>\nendobj\n");
        int xref = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append($"xref\n0 1\n0000000000 65535 f \n{objInfo} 1\n{baseOff:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {size} /Root {root} /Info {objInfo} 0 R /Prev {prev} >>\nstartxref\n{xref}\n%%EOF\n");
        return pdf.Concat(Encoding.Latin1.GetBytes(sb.ToString())).ToArray();
    }

    public static int ContarEof(byte[] pdf) => Regex.Matches(Encoding.Latin1.GetString(pdf), "%%EOF").Count;

    public static SignatureValidationOptions Anclas(params X509Certificate2[] anclas)
    {
        var o = new SignatureValidationOptions { CheckCertificateChain = true };
        foreach (var a in anclas) o.TrustedRoots.Add(a);
        return o;
    }
}

/// <summary>Copia de RectPdf y GeometriaPagina de la demo (Geometria.cs): contrato de FIRMATH ⇄ espacio de usuario del PDF.</summary>
public readonly record struct RectPdf(double X, double Y, double Ancho, double Alto)
{
    public double Derecha => X + Ancho;
    public double Abajo => Y + Alto;
    public bool Vacio => Ancho <= 0 || Alto <= 0;
    public bool SeSuperpone(RectPdf o) => !Vacio && !o.Vacio && X < o.Derecha && o.X < Derecha && Y < o.Abajo && o.Y < Abajo;
}

public readonly record struct GeometriaPagina(double CajaX, double CajaY, double CajaAncho, double CajaAlto, int Rotacion)
{
    public int Giro => ((Rotacion % 360) + 360) % 360 / 90 * 90;
    public (double Ancho, double Alto) Tamano => Giro is 90 or 270 ? (CajaAlto, CajaAncho) : (CajaAncho, CajaAlto);

    (double U, double V) VistaASinRotar(double x, double y) => Giro switch
    {
        90 => (y, CajaAlto - x),
        180 => (CajaAncho - x, CajaAlto - y),
        270 => (CajaAncho - y, x),
        _ => (x, y),
    };

    (double X, double Y) SinRotarAVista(double u, double v) => Giro switch
    {
        90 => (CajaAlto - v, u),
        180 => (CajaAncho - u, CajaAlto - v),
        270 => (v, CajaAncho - u),
        _ => (u, v),
    };

    public (double X, double Y, double Ancho, double Alto) AUsuario(RectPdf r)
    {
        var (u1, v1) = VistaASinRotar(r.X, r.Y);
        var (u2, v2) = VistaASinRotar(r.Derecha, r.Abajo);
        double uMin = Math.Min(u1, u2), uMax = Math.Max(u1, u2), vMin = Math.Min(v1, v2), vMax = Math.Max(v1, v2);
        return (CajaX + uMin, CajaY + CajaAlto - vMax, uMax - uMin, vMax - vMin);
    }

    public RectPdf AVista(double llx, double lly, double urx, double ury)
    {
        double u1 = Math.Min(llx, urx) - CajaX, u2 = Math.Max(llx, urx) - CajaX;
        double v1 = CajaY + CajaAlto - Math.Max(lly, ury), v2 = CajaY + CajaAlto - Math.Min(lly, ury);
        var (x1, y1) = SinRotarAVista(u1, v1);
        var (x2, y2) = SinRotarAVista(u2, v2);
        return new RectPdf(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));
    }
}
