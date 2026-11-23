// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using MiPdf;
using MiPdf.Rendering;
using MiPdf.Security;
using MiPdf.Signatures;
using Xunit.Abstractions;

namespace MiPdfEval;

/// <summary>Puntos 7-11: verificación y cambios posteriores, PKCS#7, DocMDP, PDF cifrado, B-T y dibujado.</summary>
public sealed class PruebasVerificacion(ITestOutputHelper salida) : IDisposable
{
    readonly Entorno e = new();
    public void Dispose() => e.Dispose();

    string Firmado(X509Certificate2 c, string nombre = "firmado.pdf", PdfSignatureOptions? o = null, string? origen = null)
    {
        var ruta = e.Ruta(nombre);
        Pdf.Firmar(origen ?? e.Pdf(), ruta, c, o);
        return ruta;
    }

    void Mostrar(IEnumerable<SignatureValidationResult> v)
    {
        foreach (var f in v)
        {
            salida.WriteLine($"{f} | subFilter={f.SubFilter} nivel={f.Level} revisión={f.SignedRevisionLength} confiable={f.IsCertificateTrusted} docMDP={f.CertificationLevel} noPermitidos={f.HasDisallowedChanges}");
            foreach (var ch in f.ChangesAfterSigning) salida.WriteLine($"    cambio: {ch}");
        }
    }

    // ---------- 7. Verificación, revisiones y cambios posteriores ----------

    [Fact]
    public void P07a_Revisiones_y_cambios_tras_la_ultima_firma_solo_firma()
    {
        using var c = Entorno.Certificado();
        var uno = Firmado(c, "uno.pdf");
        var dos = Firmado(c, "dos.pdf", origen: uno);
        var bytes = File.ReadAllBytes(dos);
        var v = PdfSignatureValidator.Validate(dos, Pdf.Anclas(Entorno.Publico(c)));
        Mostrar(v);

        // No hay una API pública de «lista de revisiones»; se deduce de SignedRevisionLength y de los %%EOF.
        var finesRevision = Regex.Matches(Encoding.Latin1.GetString(bytes), "%%EOF\r?\n?").Select(m => (long)(m.Index + m.Length)).ToList();
        salida.WriteLine($"revisiones (fin de cada %%EOF): {string.Join(", ", finesRevision)}; longitud={bytes.Length}");
        Assert.Equal(3, finesRevision.Count);
        Assert.All(v, f => Assert.Contains(finesRevision, fin => Math.Abs(fin - f.SignedRevisionLength) <= 2));
        Assert.Equal(bytes.Length, v[^1].SignedRevisionLength);

        Assert.All(v[0].ChangesAfterSigning, ch => Assert.Equal(DocumentChangeKind.Signature, ch.Kind));
        Assert.False(Verificacion.HayCambiosQueNoSonFirmas(v[0]));
        Assert.Empty(v[1].ChangesAfterSigning);
    }

    [Fact]
    public void P07b_Distingue_sello_de_documento_DSS_y_otros_cambios()
    {
        using var c = Entorno.Certificado();
        var tsa = new TsaFalsa();
        var base_ = File.ReadAllBytes(Firmado(c));

        var conSello = PdfSigner.AddDocumentTimestamp(base_, tsa);
        var ltv = PdfLtv.AddValidationData(base_, new LtvOptions { RevocationSource = new SinRevocacion() });
        salida.WriteLine($"LTV: certificados={ltv.CertificatesAdded} completo={ltv.IsComplete} avisos=[{string.Join("; ", ltv.Warnings)}] tamaño {base_.Length}→{ltv.Pdf.Length}");
        var otro = Pdf.AnadirRevisionManual(base_);

        var anclas = Pdf.Anclas(Entorno.Publico(c), tsa.Certificado);
        var vs = PdfSignatureValidator.Validate(conSello, anclas);
        var vd = PdfSignatureValidator.Validate(ltv.Pdf, anclas);
        var vo = PdfSignatureValidator.Validate(otro, anclas);
        salida.WriteLine("--- con sello de documento"); Mostrar(vs);
        salida.WriteLine("--- con /DSS"); Mostrar(vd);
        salida.WriteLine("--- con otro cambio"); Mostrar(vo);

        Assert.Equal(2, vs.Count);
        Assert.True(vs[1].IsDocumentTimestamp);
        Assert.Equal("ETSI.RFC3161", vs[1].SubFilter);
        Assert.True(vs[1].IsIntegrityValid);
        Assert.All(vs[0].ChangesAfterSigning, ch => Assert.Equal(DocumentChangeKind.DocumentTimestamp, ch.Kind));
        Assert.False(Verificacion.HayCambiosQueNoSonFirmas(vs[0]));

        Assert.Contains("/DSS", Encoding.Latin1.GetString(ltv.Pdf));
        var d = Assert.Single(vd);
        Assert.NotEmpty(d.ChangesAfterSigning);
        Assert.All(d.ChangesAfterSigning, ch => Assert.Equal(DocumentChangeKind.ValidationData, ch.Kind));
        Assert.False(Verificacion.HayCambiosQueNoSonFirmas(d));

        Assert.True(Verificacion.HayCambiosQueNoSonFirmas(Assert.Single(vo)));
    }

    [Fact]
    public void P07c_DSS_no_oculta_un_cambio_de_contenido()
    {
        // Fallo de la demo (sección 7, punto 4): un /DSS anulaba el aviso de cambios. Aquí cada revisión se analiza.
        using var c = Entorno.Certificado();
        var ruta = Firmado(c);
        using (var doc = PdfDocument.Open(ruta))
        {
            doc.GetPage(1).GetCanvas().DrawText("CAMBIO OCULTO", MiPdf.Fonts.PdfStandardFont.Helvetica, 20, 72, 300);
            doc.Save(e.Ruta("cambio.pdf"), new MiPdf.IO.PdfSaveOptions { Incremental = true });
        }
        var conDss = PdfLtv.AddValidationData(File.ReadAllBytes(e.Ruta("cambio.pdf")), new LtvOptions { RevocationSource = new SinRevocacion() }).Pdf;
        var v = Assert.Single(PdfSignatureValidator.Validate(conDss));
        Mostrar([v]);
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.HasDisallowedChanges);
        Assert.Contains(v.ChangesAfterSigning, ch => ch.Kind == DocumentChangeKind.PageContent);
    }

    [Fact]
    public void P07d_Reconoce_adbe_pkcs7_detached_de_otra_herramienta_y_la_conserva()
    {
        // Simula XETID: firma PKCS#7 (adbe.pkcs7.detached) ECDSA P-384/SHA-384 con signing-time, CMS hecho con .NET (no con miPDFlib).
        using var xetid = Entorno.Certificado(TipoClave.P384, "Firmante XETID");
        var opciones = new PdfSignatureOptions { Format = PdfSignatureFormat.Pkcs7Detached, FieldName = "XETID1", DigestAlgorithm = HashAlgorithmName.SHA384 };
        var prep = PdfSigner.PrepareExternalSignature(Entorno.PdfMinimo(), opciones, xetid, 16384);
        var cms = new SignedCms(new ContentInfo(prep.GetSignedData()), detached: true);
        var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, xetid) { DigestAlgorithm = new Oid(VerificadorIndependiente.OidSha384) };
        signer.SignedAttributes.Add(new Pkcs9SigningTime(DateTime.UtcNow));
        cms.ComputeSignature(signer, silent: true);
        var pkcs7 = e.Ruta("xetid.pdf");
        File.WriteAllBytes(pkcs7, PdfSigner.CompleteExternalSignature(prep, cms.Encode()));

        // FIRMATH firma encima con PAdES.
        using var c = Entorno.Certificado();
        var encima = Firmado(c, "encima.pdf", origen: pkcs7);

        var v = PdfSignatureValidator.Validate(encima, Pdf.Anclas(Entorno.Publico(xetid), Entorno.Publico(c)));
        Mostrar(v);
        Assert.Equal(2, v.Count);
        Assert.Equal("adbe.pkcs7.detached", v[0].SubFilter);
        Assert.Equal("ETSI.CAdES.detached", v[1].SubFilter);
        Assert.All(v, f => Assert.True(f.IsIntegrityValid));
        Assert.All(v, f => Assert.True(f.IsCertificateTrusted));
        Assert.False(v[0].HasDisallowedChanges);
        var ind = VerificadorIndependiente.Verificar(File.ReadAllBytes(encima));
        Assert.All(ind, r => Assert.True(r.Integra, r.Error));
        Assert.Equal(VerificadorIndependiente.OidSha384, ind[0].OidResumen);
        Assert.Contains(VerificadorIndependiente.OidSigningTime, ind[0].AtributosFirmados);
    }

    [Fact]
    public void P07e_Raiz_desconocida_es_integra_pero_no_confiable()
    {
        using var c = Entorno.Certificado();
        using var otra = Entorno.Certificado(TipoClave.Rsa2048, "Otra AC");
        var ruta = Firmado(c);
        foreach (var o in new[] { Pdf.Anclas(), Pdf.Anclas(Entorno.Publico(otra)) })
        {
            var f = Assert.Single(PdfSignatureValidator.Validate(ruta, o));
            salida.WriteLine($"{f} confiable={f.IsCertificateTrusted}");
            Assert.True(f.IsIntegrityValid);
            Assert.False(f.IsCertificateTrusted);
        }
        // Sin pedir la cadena no se evalúa la confianza (null).
        Assert.Null(Assert.Single(PdfSignatureValidator.Validate(ruta)).IsCertificateTrusted);
    }

    // ---------- 8. DocMDP ----------

    [Fact]
    public void P08_Detecta_firma_de_certificacion_P1()
    {
        using var c = Entorno.Certificado();
        var cert = Firmado(c, "certificado.pdf", new PdfSignatureOptions { Certification = CertificationLevel.NoChanges });
        var v = Assert.Single(PdfSignatureValidator.Validate(cert));
        Assert.Equal(CertificationLevel.NoChanges, v.CertificationLevel);
        Assert.Matches(@"/DocMDP", Encoding.Latin1.GetString(File.ReadAllBytes(cert)));

        // ¿Impide miPDFlib una firma más? Se registra lo que hace.
        var ex = Record.Exception(() => Firmado(c, "segunda.pdf", origen: cert));
        salida.WriteLine($"Segunda firma sobre P=1: {(ex == null ? "miPDFlib la PERMITE" : ex.GetType().Name + ": " + ex.Message)}");
        if (ex == null)
        {
            var v2 = PdfSignatureValidator.Validate(e.Ruta("segunda.pdf"));
            Mostrar(v2);
            Assert.True(v2[0].HasDisallowedChanges, "La certificación P=1 debe quedar marcada con cambios no permitidos.");
        }
        // Una certificación P=2 sí admite firmas.
        var p2 = Firmado(c, "p2.pdf", new PdfSignatureOptions { Certification = CertificationLevel.FormFilling });
        var tras = PdfSignatureValidator.Validate(Firmado(c, "p2-firmado.pdf", origen: p2));
        Mostrar(tras);
        Assert.Equal(CertificationLevel.FormFilling, tras[0].CertificationLevel);
        Assert.False(tras[0].HasDisallowedChanges);
    }

    // ---------- 9. PDF cifrado con contraseña de usuario ----------

    [Theory]
    [InlineData(PdfEncryptionAlgorithm.Aes256)]
    [InlineData(PdfEncryptionAlgorithm.Aes128)]
    [InlineData(PdfEncryptionAlgorithm.Rc4_128)]
    public void P09_Pdf_cifrado_se_firma_con_la_contrasena_de_usuario(PdfEncryptionAlgorithm alg)
    {
        var protegido = e.Ruta($"protegido-{alg}.pdf");
        using (var d = PdfDocument.Open(Entorno.PdfMinimo()))
        {
            d.Encrypt(new PdfEncryptionOptions { UserPassword = "abrir", OwnerPassword = "dueno", Algorithm = alg, Permissions = PdfPermissions.Print });
            d.Save(protegido);
        }
        Assert.Throws<PdfPasswordException>(() => PdfDocument.Open(protegido).GetPage(1));
        var mala = Record.Exception(() => PdfDocument.Open(protegido, "mala"));
        salida.WriteLine($"contraseña mala: {mala?.GetType().Name}: {mala?.Message}");
        Assert.IsType<PdfPasswordException>(mala);

        using var c = Entorno.Certificado();
        var destino = e.Ruta($"protegido-firmado-{alg}.pdf");
        var area = new RectPdf(72, 600, 200, 60);
        PdfRectangle rect;
        using (var d = PdfDocument.Open(protegido, "abrir")) { Assert.False(d.IsOwnerAccess); rect = Pdf.AUsuario(d.GetPage(1), area); }
        Pdf.Firmar(protegido, destino, c, new PdfSignatureOptions
        {
            Password = "abrir", Rectangle = rect,
            Appearance = new PdfSignatureAppearance { Image = MiPdf.Images.PdfImage.FromBytes(Entorno.Png()) },
        });

        var orig = File.ReadAllBytes(protegido); var firm = File.ReadAllBytes(destino);
        Assert.True(firm.AsSpan(0, orig.Length).SequenceEqual(orig));
        var v = Assert.Single(PdfSignatureValidator.Validate(destino, Pdf.Anclas(Entorno.Publico(c)), "abrir"));
        salida.WriteLine(v.ToString());
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.IsCertificateTrusted);
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(firm)).Integra);
        Assert.Equal(1, Assert.Single(Pdf.FirmasExistentes(destino, "abrir")).Pagina);
        // Sigue cifrado: sin contraseña no se abre.
        Assert.Throws<PdfPasswordException>(() => PdfSignatureValidator.Validate(destino));
    }

    // ---------- 10. Sello de tiempo B-T ----------

    [Fact]
    public void P10a_Firma_BT_con_TSA_falsa_local()
    {
        using var c = Entorno.Certificado(TipoClave.P384);
        var tsa = new TsaFalsa();
        var destino = e.Ruta("bt.pdf");
        var r = Pdf.Firmar(e.Pdf(), destino, c, new PdfSignatureOptions { TimestampClient = tsa, DigestAlgorithm = HashAlgorithmName.SHA384 });
        Assert.Equal(PadesLevel.BT, r.Level);
        Assert.Equal(1, tsa.Peticiones);

        var ind = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino)));
        Assert.True(ind.Integra, ind.Error);
        Assert.Contains(VerificadorIndependiente.OidSelloDeTiempo, ind.AtributosNoFirmados);
        // Comprobación independiente del token con .NET: corresponde a la firma del SignerInfo y lo firmó la TSA.
        var si = ind.Cms!.SignerInfos[0];
        var attr = si.UnsignedAttributes.Cast<CryptographicAttributeObject>().Single(a => a.Oid.Value == VerificadorIndependiente.OidSelloDeTiempo);
        Assert.True(Rfc3161TimestampToken.TryDecode(attr.Values[0].RawData, out var token, out _));
        Assert.True(token!.VerifySignatureForSignerInfo(si, out var certTsa));
        Assert.Equal(tsa.Certificado.Thumbprint, certTsa!.Thumbprint);

        var v = Assert.Single(PdfSignatureValidator.Validate(destino, Pdf.Anclas(Entorno.Publico(c), tsa.Certificado)));
        salida.WriteLine($"{v} nivel={v.Level} sello={v.TimestampTime:O} hash={token.TokenInfo.HashAlgorithmId.Value}");
        Assert.True(v.IsIntegrityValid);
        Assert.True(v.HasTimestamp);
        Assert.Equal(PadesLevel.BT, v.Level);
    }

    [Fact]
    public void P10b_TSA_caida_firma_BB_si_es_opcional_y_falla_si_no()
    {
        using var c = Entorno.Certificado();
        var tsa = new TsaFalsa { Fallar = true };
        var r = Pdf.Firmar(e.Pdf(), e.Ruta("opcional.pdf"), c, new PdfSignatureOptions { TimestampClient = tsa, TimestampOptional = true });
        salida.WriteLine($"nivel={r.Level} avisos=[{string.Join("; ", r.Warnings)}]");
        Assert.Equal(PadesLevel.BB, r.Level);
        Assert.NotEmpty(r.Warnings);
        var ex = Record.Exception(() => Pdf.Firmar(e.Pdf("o2.pdf"), e.Ruta("obligatorio.pdf"), c, new PdfSignatureOptions { TimestampClient = tsa }));
        salida.WriteLine($"obligatorio: {ex?.GetType().FullName}: {ex?.Message}");
        Assert.NotNull(ex);
        Assert.False(File.Exists(e.Ruta("obligatorio.pdf")));
    }

    // ---------- 11. Dibujado de páginas ----------

    [Fact]
    public void P11_Dibuja_paginas_a_RGBA_y_PNG()
    {
        var ruta = e.Pdf(paginas: 1, rotacion: 90);
        using var doc = PdfDocument.Open(Entorno.PdfMinimo(1));
        var img = PdfRenderer.Render(doc.GetPage(1), new PdfRenderOptions { Dpi = 72 });
        Assert.Equal(612, img.Width); Assert.Equal(792, img.Height);
        Assert.Equal(612 * 792 * 4, img.Rgba.Length);
        int oscuros = Dibujo.Oscuros(img);
        Assert.True(oscuros > 50, "El texto (Helvetica no incrustada, sustituida por una fuente del sistema) debe dibujarse.");
        using var rot = PdfDocument.Open(ruta);
        var r2 = PdfRenderer.Render(rot.GetPage(1), new PdfRenderOptions { Dpi = 144 });
        Assert.Equal(792 * 2, r2.Width); Assert.Equal(612 * 2, r2.Height);
        var png = PdfRenderer.RenderToPng(rot.GetPage(1), new PdfRenderOptions { Dpi = 36 });
        Assert.Equal(0x89, png[0]);
        salida.WriteLine($"72 ppp: {img.Width}x{img.Height}, píxeles oscuros={oscuros}; rotada a 144 ppp: {r2.Width}x{r2.Height}; PNG {png.Length} bytes");
    }
}
