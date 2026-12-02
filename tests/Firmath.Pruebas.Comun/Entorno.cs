// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;

namespace Firmath.Pruebas.Comun;

public enum TipoClave { Rsa2048, P256, P384, P521 }

/// <summary>Carpeta temporal por prueba, PDF mínimos escritos a mano y PNG (sin ninguna biblioteca PDF).</summary>
public sealed class Entorno : IDisposable
{
    public const string Marcador = "MARCADOR-ORIGINAL";

    public string Carpeta { get; } = Path.Combine(Path.GetTempPath(), "firmath-pruebas", Guid.NewGuid().ToString("N"));

    public Entorno() => Directory.CreateDirectory(Carpeta);

    public string Ruta(string nombre) => Path.Combine(Carpeta, nombre);

    public void Dispose()
    {
        try { Directory.Delete(Carpeta, true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public string Pdf(string nombre = "original.pdf", int paginas = 2, int rotacion = 0, (double, double, double, double)? cropBox = null)
    {
        var ruta = Ruta(nombre);
        File.WriteAllBytes(ruta, PdfMinimo(paginas, rotacion, cropBox));
        return ruta;
    }

    /// <summary>
    /// PDF 1.7 mínimo escrito a mano: xref clásica, Helvetica, título <see cref="Marcador"/> en /Info y un texto por página.
    /// MediaBox 612×792; opcionalmente /Rotate y un /CropBox distinto.
    /// </summary>
    public static byte[] PdfMinimo(int paginas = 2, int rotacion = 0, (double X1, double Y1, double X2, double Y2)? cropBox = null) =>
        PdfMinimo(paginas, rotacion, cropBox, objetoInexistente: false);

    public string PdfConObjetoInexistente(string nombre = "objeto-inexistente.pdf", int paginas = 2)
    {
        var ruta = Ruta(nombre);
        File.WriteAllBytes(ruta, PdfConObjetoInexistenteMinimo(paginas));
        return ruta;
    }

    /// <summary>
    /// Como <see cref="PdfMinimo(int, int, ValueTuple{double, double, double, double}?)"/>, pero imitando un PDF impreso
    /// desde Chrome (Skia/PDF): las páginas referencian en sus recursos un objeto («/Fantasma N 0 R») que no existe, y la
    /// tabla xref tiene para él una entrada en uso («n») con desplazamiento 0. Los motores tienen que reparar la xref.
    /// No tiene firmas.
    /// </summary>
    public static byte[] PdfConObjetoInexistenteMinimo(int paginas = 2) => PdfMinimo(paginas, 0, null, objetoInexistente: true);

    private static byte[] PdfMinimo(int paginas, int rotacion, (double X1, double Y1, double X2, double Y2)? cropBox, bool objetoInexistente)
    {
        var inv = CultureInfo.InvariantCulture;
        var objetos = new List<string>();
        var xobjetos = objetoInexistente ? $" /XObject << /Fantasma {5 + (2 * paginas)} 0 R >>" : "";
        var kids = string.Join(" ", Enumerable.Range(0, paginas).Select(i => $"{5 + (2 * i)} 0 R"));
        objetos.Add("<< /Type /Catalog /Pages 2 0 R >>");
        objetos.Add($"<< /Type /Pages /Kids [{kids}] /Count {paginas} >>");
        objetos.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        objetos.Add($"<< /Title ({Marcador}) /Producer (PDF minimo a mano) >>");
        for (int i = 0; i < paginas; i++)
        {
            var extra = rotacion != 0 ? $" /Rotate {rotacion}" : "";
            if (cropBox is { } cb) extra += string.Format(inv, " /CropBox [{0} {1} {2} {3}]", cb.X1, cb.Y1, cb.X2, cb.Y2);
            objetos.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792]{extra} /Resources << /Font << /F1 3 0 R >>{xobjetos} >> /Contents {6 + (2 * i)} 0 R >>");
            var contenido = $"BT /F1 18 Tf 72 700 Td (Pagina {i + 1} de prueba de FIRMATH) Tj ET";
            objetos.Add($"<< /Length {contenido.Length} >>\nstream\n{contenido}\nendstream");
        }
        var sb = new StringBuilder("%PDF-1.7\n%âãÏÓ\n");
        var offsets = new List<int>();
        for (int i = 0; i < objetos.Count; i++)
        {
            offsets.Add(Encoding.Latin1.GetByteCount(sb.ToString()));
            sb.Append(inv, $"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }
        if (objetoInexistente) offsets.Add(0); // el objeto «fantasma»: en uso, en el byte 0, y no existe
        int xref = Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append(inv, $"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append(inv, $"{o:D10} 00000 n \n");
        sb.Append(inv, $"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R /Info 4 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(sb.ToString());
    }

    public string PdfEtiquetado(string nombre = "etiquetado.pdf")
    {
        var ruta = Ruta(nombre);
        File.WriteAllBytes(ruta, PdfEtiquetadoMinimo());
        return ruta;
    }

    /// <summary>
    /// PDF accesible (etiquetado) escrito a mano: /MarkInfo /Marked true, /StructTreeRoot con /ParentTree, un elemento
    /// /Document y un /P con su contenido marcado (MCID 0) en la única página. Sirve para comprobar que un motor
    /// clasifica bien las revisiones de firma cuando la firma también toca la estructura lógica del documento.
    /// </summary>
    public static byte[] PdfEtiquetadoMinimo()
    {
        var inv = CultureInfo.InvariantCulture;
        const string contenido = "/P <</MCID 0>> BDC BT /F1 18 Tf 72 700 Td (Texto etiquetado de prueba) Tj ET EMC";
        var objetos = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R /MarkInfo << /Marked true >> /StructTreeRoot 7 0 R /Lang (es-CU) >>",
            "<< /Type /Pages /Kids [5 0 R] /Count 1 >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            $"<< /Title ({Marcador}) /Producer (PDF etiquetado a mano) >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R >> >> /Contents 6 0 R /StructParents 0 >>",
            $"<< /Length {contenido.Length} >>\nstream\n{contenido}\nendstream",
            "<< /Type /StructTreeRoot /K [8 0 R] /ParentTree 9 0 R /ParentTreeNextKey 1 >>",
            "<< /Type /StructElem /S /Document /P 7 0 R /K [10 0 R] >>",
            "<< /Nums [0 [10 0 R]] >>",
            "<< /Type /StructElem /S /P /P 8 0 R /Pg 5 0 R /K 0 >>",
        };
        var sb = new StringBuilder("%PDF-1.7\n%âãÏÓ\n");
        var offsets = new List<int>();
        for (int i = 0; i < objetos.Count; i++)
        {
            offsets.Add(Encoding.Latin1.GetByteCount(sb.ToString()));
            sb.Append(inv, $"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }
        int xref = Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append(inv, $"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append(inv, $"{o:D10} 00000 n \n");
        sb.Append(inv, $"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R /Info 4 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.Latin1.GetBytes(sb.ToString());
    }

    /// <summary>
    /// Añade una revisión incremental escrita a mano (sin ninguna biblioteca PDF) que reemplaza el objeto /Info:
    /// un cambio de metadatos.
    /// </summary>
    public static byte[] AnadirRevisionDeMetadatos(byte[] pdf, int objInfo = 4)
    {
        var inv = CultureInfo.InvariantCulture;
        var texto = Encoding.Latin1.GetString(pdf);
        long prev = long.Parse(System.Text.RegularExpressions.Regex.Matches(texto, @"startxref\s+(\d+)")[^1].Groups[1].Value, inv);
        int size = System.Text.RegularExpressions.Regex.Matches(texto, @"/Size\s+(\d+)").Max(m => int.Parse(m.Groups[1].Value, inv));
        var root = System.Text.RegularExpressions.Regex.Matches(texto, @"/Root\s+(\d+\s+\d+\s+R)")[^1].Groups[1].Value;
        var sb = new StringBuilder();
        if (!texto.EndsWith('\n')) sb.Append('\n');
        int inicio = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append(inv, $"{objInfo} 0 obj\n<< /Title (Titulo cambiado despues de firmar) >>\nendobj\n");
        int xref = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append(inv, $"xref\n0 1\n0000000000 65535 f \n{objInfo} 1\n{inicio:D10} 00000 n \n");
        sb.Append(inv, $"trailer\n<< /Size {size} /Root {root} /Info {objInfo} 0 R /Prev {prev} >>\nstartxref\n{xref}\n%%EOF\n");
        return [.. pdf, .. Encoding.Latin1.GetBytes(sb.ToString())];
    }

    /// <summary>
    /// Añade UNA revisión incremental escrita a mano que, a la vez, añade una firma nueva (campo invisible con su
    /// diccionario de firma y el CMS que devuelve <paramref name="firmar"/>) y reemplaza el flujo de contenido de la
    /// página 1 (objeto 6 de <see cref="PdfMinimo"/>). Parte de un PDF de <see cref="PdfMinimo"/> ya firmado
    /// (con /AcroForm 7 y /Annots en la página 5).
    /// </summary>
    public static byte[] AnadirFirmaYCambioDePagina(byte[] pdf, Func<byte[], byte[]> firmar)
    {
        var inv = CultureInfo.InvariantCulture;
        var texto = Encoding.Latin1.GetString(pdf);
        static System.Text.RegularExpressions.MatchCollection Rx(string t, string p) => System.Text.RegularExpressions.Regex.Matches(t, p);
        long prev = long.Parse(Rx(texto, @"startxref\s+(\d+)")[^1].Groups[1].Value, inv);
        int size = Rx(texto, @"/Size\s+(\d+)").Max(m => int.Parse(m.Groups[1].Value, inv));
        var root = Rx(texto, @"/Root\s+(\d+\s+\d+\s+R)")[^1].Groups[1].Value;
        var info = Rx(texto, @"/Info\s+(\d+\s+\d+\s+R)")[^1].Groups[1].Value;
        var campoViejo = Rx(texto, @"/Fields\s*\[\s*(\d+) 0 R")[^1].Groups[1].Value;
        int sig = size, campo = size + 1;
        const int HexLen = 20000;

        var sb = new StringBuilder();
        if (!texto.EndsWith('\n')) sb.Append('\n');
        var offsets = new Dictionary<int, int>();
        void Objeto(int n, string cuerpo)
        {
            offsets[n] = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
            sb.Append(inv, $"{n} 0 obj\n{cuerpo}\nendobj\n");
        }
        const string contenido = "BT /F1 18 Tf 72 400 Td (CAMBIO DESPUES DE FIRMAR) Tj ET";
        Objeto(5, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R >> >> /Contents 6 0 R /Annots [{campoViejo} 0 R {campo} 0 R] >>");
        Objeto(6, $"<< /Length {contenido.Length} >>\nstream\n{contenido}\nendstream");
        Objeto(7, $"<< /Fields [{campoViejo} 0 R {campo} 0 R] /SigFlags 3 >>");
        Objeto(sig, $"<< /Type /Sig /Filter /Adobe.PPKLite /SubFilter /ETSI.CAdES.detached /ByteRange [0 0000000000 0000000000 0000000000] /Contents <{new string('0', HexLen)}> /M (D:20260101000000Z) >>");
        Objeto(campo, $"<< /FT /Sig /T (SEGUNDA_FIRMA_Y_CAMBIO) /Subtype /Widget /Rect [0 0 0 0] /F 132 /Type /Annot /P 5 0 R /V {sig} 0 R >>");
        int xref = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append(inv, $"xref\n0 1\n0000000000 65535 f \n5 3\n{offsets[5]:D10} 00000 n \n{offsets[6]:D10} 00000 n \n{offsets[7]:D10} 00000 n \n");
        sb.Append(inv, $"{sig} 2\n{offsets[sig]:D10} 00000 n \n{offsets[campo]:D10} 00000 n \n");
        sb.Append(inv, $"trailer\n<< /Size {size + 2} /Root {root} /Info {info} /Prev {prev} >>\nstartxref\n{xref}\n%%EOF\n");

        byte[] todo = [.. pdf, .. Encoding.Latin1.GetBytes(sb.ToString())];
        var s = Encoding.Latin1.GetString(todo);
        int b = s.LastIndexOf("/Contents <", StringComparison.Ordinal) + "/Contents ".Length;
        int c = b + HexLen + 2;
        int brPos = s.LastIndexOf("/ByteRange [", StringComparison.Ordinal) + "/ByteRange [".Length;
        var rango = string.Create(inv, $"0 {b:D10} {c:D10} {todo.Length - c:D10}");
        Encoding.Latin1.GetBytes(rango).CopyTo(todo, brPos);
        var cms = firmar([.. todo.AsSpan(0, b), .. todo.AsSpan(c)]);
        var hex = Convert.ToHexString(cms).PadRight(HexLen, '0');
        Encoding.Latin1.GetBytes(hex).CopyTo(todo, b + 1);
        return todo;
    }

    /// <summary>PNG RGBA de 2×1: píxel izquierdo azul opaco y derecho transparente.</summary>
    public static byte[] Png() => Png(2, 1, [0x17, 0x40, 0x7E, 0xFF, 0x17, 0x40, 0x7E, 0x00]);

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
            return [.. GranEndian(datos.Length), .. t, .. datos, .. GranEndian((int)crc)];
        }
        static byte[] GranEndian(int v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];

        byte[] ihdr = [.. GranEndian(ancho), .. GranEndian(alto), 8, 6, 0, 0, 0];
        var crudo = new List<byte>();
        for (int y = 0; y < alto; y++)
        {
            crudo.Add(0);
            crudo.AddRange(rgba.Skip(y * ancho * 4).Take(ancho * 4));
        }
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) z.Write(crudo.ToArray());
        return [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Trozo("IHDR", ihdr), .. Trozo("IDAT", ms.ToArray()), .. Trozo("IEND", [])];
    }
}

/// <summary>Certificados autofirmados generados en la prueba. Nunca certificados reales.</summary>
public static class CertificadosDePrueba
{
    /// <summary>Contraseña de los PKCS#12 de prueba: solo existe en memoria durante la prueba.</summary>
    public const string Contrasena = "clave-de-prueba";

    /// <summary>
    /// Genera un PKCS#12 autofirmado (con un intermedio si se pide, emitido por una AC de prueba). Con <paramref name="emisor"/>
    /// el certificado lo emite una AC de prueba con ese nombre distinguido, para probar lo que se lee del emisor.
    /// </summary>
    public static byte[] Pkcs12(
        TipoClave tipo = TipoClave.Rsa2048,
        string sujeto = "CN=Prueba FIRMATH, O=Pruebas FIRMATH, C=CU",
        X509KeyUsageFlags? uso = X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation,
        DateTimeOffset? desde = null,
        DateTimeOffset? hasta = null,
        bool conIntermedio = false,
        string? emisor = null)
    {
        var d = desde ?? DateTimeOffset.UtcNow.AddDays(-1);
        var h = hasta ?? DateTimeOffset.UtcNow.AddYears(1);
        using var clave = CrearClave(tipo);
        var req = Peticion(sujeto, clave, tipo);
        if (uso is { } u) req.CertificateExtensions.Add(new X509KeyUsageExtension(u, true));

        if (!conIntermedio && emisor is null)
        {
            using var auto = req.CreateSelfSigned(d, h);
            return auto.Export(X509ContentType.Pfx, Contrasena);
        }

        using var rsaAc = RSA.Create(2048);
        var reqAc = new CertificateRequest(emisor ?? "CN=AC de prueba FIRMATH, O=Pruebas FIRMATH, C=CU", rsaAc, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        reqAc.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        reqAc.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        using var ac = reqAc.CreateSelfSigned(d.AddDays(-1), h.AddDays(1));
        using var emitido = req.Create(ac.SubjectName, X509SignatureGenerator.CreateForRSA(rsaAc, RSASignaturePadding.Pkcs1), d, h, RandomNumberGenerator.GetBytes(8));
        using var conClave = AnadirClave(emitido, clave);
        var coleccion = new X509Certificate2Collection { conClave, X509CertificateLoader.LoadCertificate(ac.RawData) };
        return coleccion.Export(X509ContentType.Pfx, Contrasena)!;
    }

    /// <summary>
    /// Vuelve a codificar en BER con longitud indefinida solo la SEQUENCE exterior de un PKCS#12 en DER
    /// (<c>30 80 … 00 00</c>). El contenido no cambia; lo interior sigue en DER.
    /// </summary>
    public static byte[] CodificadoEnBerIndefinido(byte[] der)
    {
        ArgumentNullException.ThrowIfNull(der);
        if (der.Length < 2 || der[0] != 0x30 || der[1] == 0x80 || der[1] > 0x84)
        {
            throw new ArgumentException("Se esperaba la SEQUENCE DER de longitud definida.", nameof(der));
        }

        // Cabecera DER: 30 LL (forma corta) o 30 8N seguido de N bytes de longitud.
        var cabecera = der[1] < 0x80 ? 2 : 2 + (der[1] & 0x7F);
        var contenido = der.AsSpan(cabecera);
        var salida = new byte[2 + contenido.Length + 2];
        salida[0] = 0x30;
        salida[1] = 0x80;
        contenido.CopyTo(salida.AsSpan(2));
        return salida;
    }

    /// <summary>
    /// Reescribe un PKCS#12 con BouncyCastle sin codificación DER (su valor por defecto): la SEQUENCE exterior y los
    /// contenidos (las SEQUENCE y los [0] con longitud indefinida, dentro también), como lo escriben las herramientas. El certificado y
    /// la clave son los mismos que los de <paramref name="der"/>.
    /// </summary>
    public static byte[] EnBerComoLoEscribenLasHerramientas(byte[] der)
    {
        ArgumentNullException.ThrowIfNull(der);
        var origen = new Pkcs12StoreBuilder().Build();
        using (var entrada = new MemoryStream(der, writable: false))
        {
            origen.Load(entrada, Contrasena.ToCharArray());
        }

        var destino = new Pkcs12StoreBuilder().Build();
        foreach (var alias in origen.Aliases)
        {
            if (origen.IsKeyEntry(alias))
            {
                destino.SetKeyEntry(alias, origen.GetKey(alias), origen.GetCertificateChain(alias));
            }
            else if (origen.IsCertificateEntry(alias))
            {
                destino.SetCertificateEntry(alias, origen.GetCertificate(alias));
            }
        }

        using var salida = new MemoryStream();
        destino.Save(salida, Contrasena.ToCharArray(), new SecureRandom());
        return salida.ToArray();
    }

    /// <summary>Carga un PKCS#12 de prueba como lo haría la app (clave efímera en memoria).</summary>
    public static X509Certificate2 Cargar(byte[] pkcs12) =>
        X509CertificateLoader.LoadPkcs12(pkcs12, Contrasena, X509KeyStorageFlags.EphemeralKeySet);

    internal static AsymmetricAlgorithm CrearClave(TipoClave tipo) => tipo switch
    {
        TipoClave.P256 => ECDsa.Create(ECCurve.NamedCurves.nistP256),
        TipoClave.P384 => ECDsa.Create(ECCurve.NamedCurves.nistP384),
        TipoClave.P521 => ECDsa.Create(ECCurve.NamedCurves.nistP521),
        _ => RSA.Create(2048),
    };

    internal static CertificateRequest Peticion(string sujeto, AsymmetricAlgorithm clave, TipoClave tipo) => clave switch
    {
        RSA rsa => new CertificateRequest(sujeto, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1),
        ECDsa ec => new CertificateRequest(sujeto, ec, tipo switch
        {
            TipoClave.P384 => HashAlgorithmName.SHA384,
            TipoClave.P521 => HashAlgorithmName.SHA512,
            _ => HashAlgorithmName.SHA256,
        }),
        _ => throw new NotSupportedException(),
    };

    internal static X509Certificate2 AnadirClave(X509Certificate2 c, AsymmetricAlgorithm clave) => clave switch
    {
        RSA rsa => c.CopyWithPrivateKey(rsa),
        ECDsa ec => c.CopyWithPrivateKey(ec),
        _ => throw new NotSupportedException(),
    };
}
