// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using MiPdf;
using MiPdf.Images;
using MiPdf.Rendering;
using MiPdf.Signatures;
using Xunit.Abstractions;

namespace MiPdfEval;

/// <summary>Puntos 1-6 del encargo: firma B-B incremental, algoritmos, segunda firma, manipulación, firma visible/invisible y firmas existentes.</summary>
public sealed class PruebasFirma(ITestOutputHelper salida) : IDisposable
{
    readonly Entorno e = new();
    public void Dispose() => e.Dispose();

    // ---------- 1. Firma incremental B-B ----------

    [Fact]
    public void P01_Firma_BB_incremental_PAdES_y_original_intacto()
    {
        using var c = Entorno.Certificado();
        var original = e.Pdf();
        var antes = File.ReadAllBytes(original);
        var destino = e.Ruta("bb.pdf");

        var r = Pdf.Firmar(original, destino, c);

        var despues = File.ReadAllBytes(original);
        Assert.Equal(SHA256.HashData(antes), SHA256.HashData(despues));              // el original no se toca
        var firmado = File.ReadAllBytes(destino);
        Assert.True(firmado.AsSpan(0, antes.Length).SequenceEqual(antes), "El firmado debe empezar con los bytes del original.");
        Assert.Equal(PadesLevel.BB, r.Level);
        Assert.Matches(@"/SubFilter\s*/ETSI\.CAdES\.detached", Encoding.Latin1.GetString(firmado, antes.Length, firmado.Length - antes.Length));

        var ind = Assert.Single(VerificadorIndependiente.Verificar(firmado));
        Assert.True(ind.Integra, ind.Error);
        Assert.True(ind.CubreTodo);
        Assert.Contains(VerificadorIndependiente.OidSigningCertificateV2, ind.AtributosFirmados);
        Assert.DoesNotContain(VerificadorIndependiente.OidSigningTime, ind.AtributosFirmados);

        var v = Assert.Single(PdfSignatureValidator.Validate(destino));
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.CoversWholeDocument);
        Assert.Equal("ETSI.CAdES.detached", v.SubFilter);
        Assert.Equal(PadesLevel.BB, v.Level);
        Assert.Equal("Prueba FIRMATH", v.SignerName);
        Assert.Equal("Aprobado", v.Reason);
        Assert.Equal("La Habana", v.Location);
        salida.WriteLine($"bytes original={antes.Length} firmado={firmado.Length} atributos=[{string.Join(", ", ind.AtributosFirmados)}] {v}");
    }

    // ---------- 2. RSA y ECDSA, hash según la clave ----------

    [Theory]
    [InlineData(TipoClave.Rsa2048, VerificadorIndependiente.OidSha256, "1.2.840.113549.1.1.1|1.2.840.113549.1.1.11")]
    [InlineData(TipoClave.P256, VerificadorIndependiente.OidSha256, "1.2.840.10045.4.3.2")]
    [InlineData(TipoClave.P384, VerificadorIndependiente.OidSha384, "1.2.840.10045.4.3.3")]
    public void P02_Algoritmos_hash_segun_la_clave(TipoClave tipo, string oidResumen, string oidsFirma)
    {
        using var c = Entorno.Certificado(tipo, $"Firmante {tipo}");
        var destino = e.Ruta($"alg-{tipo}.pdf");
        Pdf.Firmar(e.Pdf(), destino, c, new PdfSignatureOptions { DigestAlgorithm = Entorno.HashSegunClave(c) });

        var ind = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino)));
        Assert.True(ind.Integra, ind.Error);
        Assert.Equal(oidResumen, ind.OidResumen);
        Assert.Contains(ind.OidFirma, oidsFirma.Split('|'));
        var v = Assert.Single(PdfSignatureValidator.Validate(destino, Pdf.Anclas(Entorno.Publico(c))));
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.IsCertificateTrusted);
        salida.WriteLine($"{tipo}: resumen={ind.OidResumen} firma={ind.OidFirma} confiable={v.IsCertificateTrusted}");
    }

    [Fact]
    public void P02b_Sin_indicar_DigestAlgorithm_una_clave_P384_firma_con_SHA256()
    {
        // Informativo: miPDFlib NO elige el hash por la clave; FIRMATH debe pasar DigestAlgorithm (Entorno.HashSegunClave).
        using var c = Entorno.Certificado(TipoClave.P384);
        var destino = e.Ruta("p384-por-defecto.pdf");
        Pdf.Firmar(e.Pdf(), destino, c);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino)));
        Assert.True(ind.Integra, ind.Error);
        Assert.Equal(VerificadorIndependiente.OidSha256, ind.OidResumen);
    }

    // ---------- 3. Segunda firma ----------

    [Fact]
    public void P03_Segunda_firma_conserva_la_primera()
    {
        using var c1 = Entorno.Certificado(TipoClave.Rsa2048, "Primera Persona");
        using var c2 = Entorno.Certificado(TipoClave.P384, "Segunda Persona");
        var uno = e.Ruta("uno.pdf");
        var dos = e.Ruta("dos.pdf");
        var original = e.Pdf();
        var p1 = Pdf.AUsuario(PdfDocument.Open(original).GetPage(1), new RectPdf(72, 600, 200, 70));
        Pdf.Firmar(original, uno, c1, new PdfSignatureOptions { Rectangle = p1, Appearance = new() { Image = PdfImage.FromBytes(Entorno.Png()) } });
        var p2 = Pdf.AUsuario(PdfDocument.Open(uno).GetPage(1), new RectPdf(320, 600, 200, 70));
        Pdf.Firmar(uno, dos, c2, new PdfSignatureOptions { Rectangle = p2, DigestAlgorithm = HashAlgorithmName.SHA384, Appearance = new() { Image = PdfImage.FromBytes(Entorno.Png()) } });

        var a = File.ReadAllBytes(uno); var b = File.ReadAllBytes(dos);
        Assert.True(b.AsSpan(0, a.Length).SequenceEqual(a), "La segunda firma debe ser incremental.");

        var ind = VerificadorIndependiente.Verificar(b);
        Assert.Equal(2, ind.Count);
        Assert.All(ind, r => Assert.True(r.Integra, r.Error));
        Assert.Equal(new[] { false, true }, ind.Select(r => r.CubreTodo));
        Assert.All(ind, r => Assert.Contains(VerificadorIndependiente.OidSigningCertificateV2, r.AtributosFirmados));
        Assert.All(ind, r => Assert.DoesNotContain(VerificadorIndependiente.OidSigningTime, r.AtributosFirmados));

        var v = PdfSignatureValidator.Validate(dos, Pdf.Anclas(Entorno.Publico(c1), Entorno.Publico(c2)));
        Assert.Equal(2, v.Count);
        Assert.All(v, f => Assert.True(f.IsIntegrityValid));
        Assert.All(v, f => Assert.True(f.IsCertificateTrusted));
        Assert.Equal(new[] { "Primera Persona", "Segunda Persona" }, v.Select(f => f.SignerName));
        Assert.False(v[0].HasDisallowedChanges);
        Assert.NotEmpty(v[0].ChangesAfterSigning);
        foreach (var ch in v[0].ChangesAfterSigning) salida.WriteLine($"cambio tras la 1.ª firma: {ch}");
        Assert.All(v[0].ChangesAfterSigning, ch => Assert.True(ch.IsPermitted));
    }

    // ---------- 4. Manipulación (port de PruebasFirmath.cs:181-239) ----------

    (string Ruta, byte[] Bytes, long[] Rango, X509Certificate2 Cert) FirmadoParaAlterar()
    {
        var c = Entorno.Certificado();
        var ruta = e.Ruta("base.pdf");
        Pdf.Firmar(e.Pdf(), ruta, c);
        var bytes = File.ReadAllBytes(ruta);
        return (ruta, bytes, Assert.Single(VerificadorIndependiente.Verificar(bytes)).Rango, c);
    }

    SignatureValidationResult ValidarTras(byte[] bytes, string nombre, X509Certificate2 c)
    {
        var ruta = e.Ruta(nombre);
        File.WriteAllBytes(ruta, bytes);
        return Assert.Single(PdfSignatureValidator.Validate(ruta, Pdf.Anclas(Entorno.Publico(c))));
    }

    [Fact]
    public void P04a_Byte_alterado_dentro_del_ByteRange_es_documento_modificado()
    {
        var (_, bytes, _, c) = FirmadoParaAlterar();
        int i = Encoding.Latin1.GetString(bytes).IndexOf(Entorno.Marcador, StringComparison.Ordinal);
        Assert.True(i > 0);
        bytes[i] = (byte)'X';
        var v = ValidarTras(bytes, "dentro.pdf", c);
        salida.WriteLine(v.ToString());
        Assert.False(v.IsIntegrityValid);
        Assert.False(Assert.Single(VerificadorIndependiente.Verificar(bytes)).Integra);
    }

    [Fact]
    public void P04b_Byte_alterado_en_el_CMS_invalida()
    {
        var (_, bytes, r, c) = FirmadoParaAlterar();
        long inicio = r[0] + r[1] + 1;
        var hex = Encoding.Latin1.GetString(bytes, (int)inicio, (int)(r[2] - inicio - 1));
        int pos = (int)inicio + hex.TrimEnd('0').Length - 10;
        bytes[pos] = (byte)(bytes[pos] == (byte)'0' ? '1' : '0');
        var v = ValidarTras(bytes, "fuera.pdf", c);
        salida.WriteLine(v.ToString());
        Assert.False(v.IsIntegrityValid);
        Assert.False(Assert.Single(VerificadorIndependiente.Verificar(bytes)).Integra);
    }

    [Fact]
    public void P04c_Relleno_de_ceros_de_Contents_no_afecta()
    {
        var (_, bytes, r, c) = FirmadoParaAlterar();
        Assert.Equal((byte)'0', bytes[r[2] - 3]);
        bytes[r[2] - 3] = (byte)'1'; // dentro del relleno tras el DER
        var v = ValidarTras(bytes, "relleno.pdf", c);
        salida.WriteLine(v.ToString());
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.IsCertificateTrusted);
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(bytes)).Integra);
    }

    [Fact]
    public void P04d_Revision_anadida_despues_de_la_firma_se_detecta()
    {
        var (_, bytes, _, c) = FirmadoParaAlterar();
        var alterado = Pdf.AnadirRevisionManual(bytes); // revisión escrita a mano, sin miPDFlib: cambia /Info /Title
        var v = ValidarTras(alterado, "anadido.pdf", c);
        foreach (var ch in v.ChangesAfterSigning) salida.WriteLine($"cambio: {ch}");
        Assert.True(v.IsIntegrityValid);
        Assert.False(v.CoversWholeDocument);
        Assert.Contains(v.ChangesAfterSigning, ch => ch.Kind == DocumentChangeKind.Metadata);
        Assert.True(Verificacion.HayCambiosQueNoSonFirmas(v));
        var ind = Assert.Single(VerificadorIndependiente.Verificar(alterado));
        Assert.True(ind.Integra);
        Assert.False(ind.CubreTodo);
    }

    [Fact]
    public void P04e_Cambio_de_contenido_de_pagina_tras_la_firma_no_esta_permitido()
    {
        var (ruta, _, _, c) = FirmadoParaAlterar();
        using (var doc = PdfDocument.Open(ruta))
        {
            doc.GetPage(1).GetCanvas().DrawText("AÑADIDO DESPUÉS", MiPdf.Fonts.PdfStandardFont.Helvetica, 24, 72, 400);
            doc.Save(e.Ruta("contenido.pdf"), new MiPdf.IO.PdfSaveOptions { Incremental = true });
        }
        var v = Assert.Single(PdfSignatureValidator.Validate(e.Ruta("contenido.pdf"), Pdf.Anclas(Entorno.Publico(c))));
        foreach (var ch in v.ChangesAfterSigning) salida.WriteLine($"cambio: {ch}");
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.HasDisallowedChanges);
        Assert.Contains(v.ChangesAfterSigning, ch => ch.Kind == DocumentChangeKind.PageContent && !ch.IsPermitted);
    }

    // ---------- 5. Firma visible e invisible ----------

    public static TheoryData<int, bool> Paginas => new() { { 0, false }, { 0, true }, { 90, false }, { 90, true }, { 180, false }, { 270, true } };

    [Theory]
    [MemberData(nameof(Paginas))]
    public void P05a_Firma_visible_PNG_transparente_con_CropBox_y_Rotate(int rotacion, bool conCropBox)
    {
        using var c = Entorno.Certificado();
        var original = e.Pdf(paginas: 1, rotacion: rotacion, cropBox: conCropBox ? (50, 100, 562, 742) : null);
        var area = new RectPdf(60, 80, 180, 60); // vista: origen arriba a la izquierda, página ya rotada
        var destino = e.Ruta($"visible-{rotacion}-{conCropBox}.pdf");
        PdfRectangle rect;
        using (var d = PdfDocument.Open(original)) rect = Pdf.AUsuario(d.GetPage(1), area);
        Pdf.Firmar(original, destino, c, new PdfSignatureOptions
        {
            PageNumber = 1, Rectangle = rect,
            Appearance = new PdfSignatureAppearance { Image = PdfImage.FromBytes(Entorno.Png()), ImagePosition = SignatureImagePosition.ImageOnly },
        });

        var bytes = File.ReadAllBytes(destino);
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(bytes)).Integra);
        var texto = Encoding.Latin1.GetString(bytes);
        Assert.Matches(@"/Subtype\s*/Image", texto);
        Assert.Matches(@"/SMask", texto); // la transparencia del PNG se conserva como máscara suave

        // El campo queda donde se pidió (ida y vuelta por GeometriaPagina).
        var f = Assert.Single(Pdf.FirmasExistentes(destino));
        Assert.Equal(1, f.Pagina);
        Assert.Equal(area.X, f.Area.X, 1); Assert.Equal(area.Y, f.Area.Y, 1);
        Assert.Equal(area.Ancho, f.Area.Ancho, 1); Assert.Equal(area.Alto, f.Area.Alto, 1);

        // Y se ve donde se pidió y derecha: se dibuja la página a 72 ppp (1 px = 1 pt en la vista).
        using var doc = PdfDocument.Open(destino);
        var img = PdfRenderer.Render(doc.GetPage(1), new PdfRenderOptions { Dpi = 72 });
        var (dentro, fuera, cx) = Dibujo.Azules(img, area);
        salida.WriteLine($"rot={rotacion} crop={conCropBox} img={img.Width}x{img.Height} rect={rect} azules dentro={dentro} fuera={fuera} centroX={cx:F1} (centro del área {area.X + area.Ancho / 2})");
        var tam = Pdf.Geometria(doc.GetPage(1)).Tamano;
        Assert.Equal((int)Math.Round(tam.Ancho), img.Width);
        Assert.Equal((int)Math.Round(tam.Alto), img.Height);
        Assert.True(dentro > 500, "La imagen de la firma debe verse dentro del área.");
        Assert.Equal(0, fuera);
        Assert.True(cx < area.X + area.Ancho / 2, "El píxel opaco (izquierdo) del PNG debe quedar a la izquierda en la vista: la apariencia va derecha.");
    }

    [Fact]
    public void P05b_Firma_visible_en_la_pagina_pedida()
    {
        using var c = Entorno.Certificado();
        var original = e.Pdf(paginas: 3);
        var destino = e.Ruta("pagina2.pdf");
        var area = new RectPdf(72, 600, 200, 70);
        Pdf.Firmar(original, destino, c, new PdfSignatureOptions
        {
            PageNumber = 2, Rectangle = Pdf.AUsuario(PdfDocument.Open(original).GetPage(2), area),
            Appearance = new PdfSignatureAppearance { Image = PdfImage.FromBytes(Entorno.Png()) },
        });
        var f = Assert.Single(Pdf.FirmasExistentes(destino));
        Assert.Equal(2, f.Pagina);
        Assert.Equal(area, f.Area with { X = Math.Round(f.Area.X, 3), Y = Math.Round(f.Area.Y, 3), Ancho = Math.Round(f.Area.Ancho, 3), Alto = Math.Round(f.Area.Alto, 3) });
        Assert.True(Assert.Single(PdfSignatureValidator.Validate(destino)).IsIntegrityValid);
    }

    [Fact]
    public void P05c_Firma_invisible()
    {
        using var c = Entorno.Certificado();
        var destino = e.Ruta("invisible.pdf");
        Pdf.Firmar(e.Pdf(), destino, c);
        var f = Assert.Single(Pdf.FirmasExistentes(destino));
        Assert.Equal(0, f.Pagina);
        Assert.True(f.Firmada);
        Assert.DoesNotMatch(@"/Subtype\s*/Image", Encoding.Latin1.GetString(File.ReadAllBytes(destino)));
    }

    // ---------- 6. Detección de firmas existentes ----------

    [Fact]
    public void P06_Lista_firmas_existentes_y_detecta_solapamiento()
    {
        using var c = Entorno.Certificado();
        var original = e.Pdf(paginas: 2, rotacion: 90);
        var a1 = new RectPdf(72, 100, 200, 70);
        var a2 = new RectPdf(400, 300, 150, 60);
        var uno = e.Ruta("uno.pdf"); var dos = e.Ruta("dos.pdf"); var tres = e.Ruta("tres.pdf");
        Pdf.Firmar(original, uno, c, new() { PageNumber = 1, Rectangle = Pdf.AUsuario(PdfDocument.Open(original).GetPage(1), a1) });
        Pdf.Firmar(uno, dos, c, new() { PageNumber = 2, Rectangle = Pdf.AUsuario(PdfDocument.Open(uno).GetPage(2), a2) });
        Pdf.Firmar(dos, tres, c); // invisible

        var firmas = Pdf.FirmasExistentes(tres);
        foreach (var f in firmas) salida.WriteLine(f.ToString());
        Assert.Equal(3, firmas.Count);
        var visibles = firmas.Where(f => f.Pagina > 0).ToList();
        Assert.Equal(new[] { 1, 2 }, visibles.Select(f => f.Pagina));
        Assert.Equal(a1.X, visibles[0].Area.X, 1); Assert.Equal(a1.Y, visibles[0].Area.Y, 1);
        Assert.Equal(a2.Ancho, visibles[1].Area.Ancho, 1); Assert.Equal(a2.Alto, visibles[1].Area.Alto, 1);

        // Regla de FIRMATH: no colocar encima de otra firma en la misma página.
        var nueva = new RectPdf(150, 140, 200, 70);
        Assert.Contains(visibles, f => f.Pagina == 1 && f.Area.SeSuperpone(nueva));
        Assert.DoesNotContain(visibles, f => f.Pagina == 2 && f.Area.SeSuperpone(nueva));
    }

    // ---------- Extra: PDF dañados (port de Pdf_danado) ----------

    [Theory]
    [InlineData("basura")]
    [InlineData("truncado")]
    [InlineData("vacio")]
    public void P00_Pdf_danado_da_PdfException_y_no_deja_archivo(string tipo)
    {
        using var c = Entorno.Certificado();
        var bueno = e.Ruta("bueno.pdf");
        Pdf.Firmar(e.Pdf(), bueno, c);
        var ruta = e.Ruta($"{tipo}.pdf");
        File.WriteAllBytes(ruta, tipo switch
        {
            "basura" => Encoding.ASCII.GetBytes("%PDF-1.7\nesto no es un PDF de verdad\n%%EOF"),
            "truncado" => File.ReadAllBytes(bueno)[..200],
            _ => [],
        });
        var ex1 = Record.Exception(() => PdfSignatureValidator.Validate(ruta));
        var ex2 = Record.Exception(() => Pdf.Firmar(ruta, e.Ruta($"{tipo}-firmado.pdf"), c));
        salida.WriteLine($"validar: {ex1?.GetType().Name}: {ex1?.Message}");
        salida.WriteLine($"firmar:  {ex2?.GetType().Name}: {ex2?.Message}");
        if (ex1 == null)
        {
            // Hallazgo: con un PDF truncado, Validate no lanza: repara el documento y devuelve una lista (vacía).
            // FIRMATH debe abrir antes con PdfDocument.Open y tratar WasRepaired como «PDF dañado».
            var lista = PdfSignatureValidator.Validate(ruta);
            using var d = PdfDocument.Open(ruta);
            salida.WriteLine($"validar devolvió {lista.Count} firmas; WasRepaired={d.WasRepaired}; diagnósticos={d.Diagnostics.Count}");
            Assert.Empty(lista);
            Assert.True(d.WasRepaired);
        }
        else Assert.IsAssignableFrom<PdfException>(ex1);
        Assert.IsAssignableFrom<PdfException>(ex2);
        Assert.False(File.Exists(e.Ruta($"{tipo}-firmado.pdf")));
        Assert.Empty(Directory.GetFiles(e.Carpeta, "*.tmp"));
    }
}

public static class Verificacion
{
    /// <summary>Regla de FIRMATH: después de la última firma solo se admiten firmas, sellos de documento y /DSS.</summary>
    public static bool HayCambiosQueNoSonFirmas(SignatureValidationResult ultima) =>
        ultima.ChangesAfterSigning.Any(ch => ch.Kind is not (DocumentChangeKind.Signature or DocumentChangeKind.DocumentTimestamp or DocumentChangeKind.ValidationData));
}

public static class Dibujo
{
    /// <summary>Cuenta píxeles azulados (el azul del PNG) dentro y fuera del área, y la x media de los de dentro.</summary>
    public static (int Dentro, int Fuera, double CentroX) Azules(RenderedPage img, RectPdf area)
    {
        int dentro = 0, fuera = 0; double sx = 0;
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                int i = (y * img.Width + x) * 4;
                byte r = img.Rgba[i], g = img.Rgba[i + 1], b = img.Rgba[i + 2];
                if (!(b > r + 40 && b > g + 20)) continue;
                bool en = x >= area.X - 2 && x <= area.Derecha + 2 && y >= area.Y - 2 && y <= area.Abajo + 2;
                if (en) { dentro++; sx += x; } else fuera++;
            }
        return (dentro, fuera, dentro == 0 ? double.NaN : sx / dentro);
    }

    public static int Oscuros(RenderedPage img)
    {
        int n = 0;
        for (int i = 0; i < img.Rgba.Length; i += 4) if (img.Rgba[i] < 100 && img.Rgba[i + 1] < 100 && img.Rgba[i + 2] < 100) n++;
        return n;
    }
}
