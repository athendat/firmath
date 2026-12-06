// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;
using Firmath.Infrastructure.Cms;
using Firmath.Pruebas.Comun;

namespace Firmath.Pdf.Contract.Tests;

/// <summary>
/// Batería abstracta de contrato de <see cref="IPdfEngine"/> (ADR 0003): todo motor debe superarla.
/// Cada motor la hereda e implementa <see cref="CrearMotor"/>. Las firmas se comprueban siempre con el
/// verificador independiente, nunca con el veredicto del motor.
/// </summary>
public abstract class ContratoDelMotorPdf : IDisposable
{
    private readonly Entorno e = new();
    private readonly FirmanteCmsCades cms = new();
    private readonly VerificadorDeCms verificador = new();

    protected abstract IPdfEngine CrearMotor();

    public void Dispose()
    {
        e.Dispose();
        GC.SuppressFinalize(this);
    }

    private PeticionDeFirmaPdf Peticion(string origen, string destino, CertificadoAbierto c, AlgoritmoHash hash = AlgoritmoHash.Sha256) =>
        new(origen, destino, hash, datos => cms.Firmar(datos, c, hash)) { CertificadoFirmante = c.Certificado.RawData };

    [Fact]
    public void Firma_invisible_incremental_PAdES_que_el_verificador_independiente_da_por_integra()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = e.Pdf();
        var antes = File.ReadAllBytes(original);
        var destino = e.Ruta("invisible.pdf");

        CrearMotor().Firmar(Peticion(original, destino, c));

        Assert.Equal(antes, File.ReadAllBytes(original));
        var firmado = File.ReadAllBytes(destino);
        Assert.True(firmado.AsSpan(0, antes.Length).SequenceEqual(antes), "El firmado debe empezar con los bytes del original.");
        Assert.Contains("/ETSI.CAdES.detached", System.Text.Encoding.Latin1.GetString(firmado, antes.Length, firmado.Length - antes.Length), StringComparison.Ordinal);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(firmado));
        Assert.True(ind.Integra, ind.Error);
        Assert.True(ind.CubreTodo);
        Assert.Contains(VerificadorIndependiente.OidSigningCertificateV2, ind.AtributosFirmados);
        Assert.DoesNotContain(VerificadorIndependiente.OidSigningTime, ind.AtributosFirmados);
        Assert.DoesNotContain("/Subtype /Image", System.Text.Encoding.Latin1.GetString(firmado), StringComparison.Ordinal);
    }

    [Fact]
    public void Abrir_informa_de_las_paginas_con_su_MediaBox_CropBox_y_rotacion()
    {
        var ruta = e.Pdf(paginas: 2, rotacion: 90, cropBox: (50, 100, 562, 742));

        var doc = CrearMotor().Abrir(ruta);

        Assert.Equal([1, 2], doc.Paginas.Select(p => p.Numero));
        Assert.All(doc.Paginas, p =>
        {
            Assert.Equal(new CajaPdf(0, 0, 612, 792), p.MediaBox);
            Assert.Equal(new CajaPdf(50, 100, 562, 742), p.CropBox);
            Assert.Equal(90, p.Rotacion);
        });
        Assert.Empty(doc.CamposDeFirma);
        Assert.Equal(NivelDocMdp.SinCertificacion, doc.DocMdp);
    }

    [Fact]
    public void Firma_visible_con_PNG_en_la_pagina_y_el_rectangulo_pedidos()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = e.Pdf(paginas: 3);
        var destino = e.Ruta("visible.pdf");
        var rect = CajaPdf.DesdeTamano(72, 100, 200, 70);

        CrearMotor().Firmar(Peticion(original, destino, c) with { Colocacion = new Colocacion(2, rect), AparienciaPng = Entorno.Png() });

        var bytes = File.ReadAllBytes(destino);
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(bytes)).Integra);
        Assert.Matches(@"/Subtype\s*/Image", System.Text.Encoding.Latin1.GetString(bytes));
        var campo = Assert.Single(CrearMotor().Abrir(destino).CamposDeFirma);
        Assert.True(campo.Firmado);
        Assert.Equal(2, campo.Pagina);
        Assert.Equal(rect, Redondear(campo.Rectangulo!.Value));
    }

    public static TheoryData<int, bool> PaginasGiradas => new() { { 0, true }, { 90, false }, { 90, true }, { 180, false }, { 270, true } };

    [Theory]
    [MemberData(nameof(PaginasGiradas))]
    public void La_apariencia_se_ve_derecha_y_dentro_del_area_con_CropBox_y_pagina_girada(int rotacion, bool conCropBox)
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = e.Pdf(paginas: 1, rotacion: rotacion, cropBox: conCropBox ? (50, 100, 562, 742) : null);
        var area = new Core.Firma.AreaEnPagina(60, 80, 180, 60); // vista: origen arriba a la izquierda, página ya girada
        var geometria = Core.Firma.GeometriaPagina.De(CrearMotor().Abrir(original).Paginas[0]);
        var destino = e.Ruta("girada.pdf");

        CrearMotor().Firmar(Peticion(original, destino, c) with
        {
            Colocacion = new Colocacion(1, geometria.AUsuario(area)),
            AparienciaPng = Entorno.Png(),
        });

        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino))).Integra);
        var (dentro, fuera, centroX) = Dibujo.Azules(destino, area);
        Assert.True(dentro > 500, $"La imagen de la firma debe verse dentro del área (azules dentro: {dentro}).");
        Assert.Equal(0, fuera);
        Assert.True(centroX < area.X + (area.Ancho / 2), "El píxel opaco (el izquierdo) del PNG debe verse a la izquierda: la apariencia va derecha.");
    }

    [Fact]
    public void Abrir_lista_los_campos_de_firma_vacios_y_firmar_no_los_reutiliza()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var conCampos = e.Ruta("campos.pdf");
        File.WriteAllBytes(conCampos, Dibujo.AnadirCamposDeFirmaVacios(File.ReadAllBytes(e.Pdf())));
        var destino = e.Ruta("campos-firmado.pdf");

        var campos = CrearMotor().Abrir(conCampos).CamposDeFirma;
        CrearMotor().Firmar(Peticion(conCampos, destino, c));

        Assert.Equal(
            [new CampoDeFirmaPdf("Vacio1", 1, new CajaPdf(100, 200, 300, 260), false), new CampoDeFirmaPdf("Vacio2", 2, new CajaPdf(50, 50, 150, 100), false)],
            campos.Select(f => f with { Rectangulo = Redondear(f.Rectangulo!.Value) }));
        var despues = CrearMotor().Abrir(destino).CamposDeFirma;
        Assert.Equal(3, despues.Count);
        Assert.Equal(["Vacio1", "Vacio2"], despues.Where(f => !f.Firmado).Select(f => f.Nombre));
        Assert.Equal(0, Assert.Single(despues, f => f.Firmado).Pagina);
    }

    [Fact]
    public void Una_firma_invisible_aparece_como_campo_firmado_sin_pagina()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var destino = e.Ruta("invisible.pdf");

        CrearMotor().Firmar(Peticion(e.Pdf(), destino, c));

        var campo = Assert.Single(CrearMotor().Abrir(destino).CamposDeFirma);
        Assert.True(campo.Firmado);
        Assert.Equal(0, campo.Pagina);
        Assert.Null(campo.Rectangulo);
    }

    [Fact]
    public void La_segunda_firma_es_incremental_y_conserva_la_primera()
    {
        using var c1 = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.Rsa2048, "CN=Primera Persona, C=CU"));
        using var c2 = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.P384, "CN=Segunda Persona, C=CU"));
        var uno = e.Ruta("uno.pdf");
        var dos = e.Ruta("dos.pdf");
        var r1 = CajaPdf.DesdeTamano(72, 600, 200, 70);
        var r2 = CajaPdf.DesdeTamano(320, 600, 200, 70);

        CrearMotor().Firmar(Peticion(e.Pdf(), uno, c1) with { Colocacion = new Colocacion(1, r1), AparienciaPng = Entorno.Png() });
        CrearMotor().Firmar(Peticion(uno, dos, c2, AlgoritmoHash.Sha384) with { Colocacion = new Colocacion(1, r2), AparienciaPng = Entorno.Png() });

        var a = File.ReadAllBytes(uno);
        var b = File.ReadAllBytes(dos);
        Assert.True(b.AsSpan(0, a.Length).SequenceEqual(a), "La segunda firma debe ser incremental.");
        var ind = VerificadorIndependiente.Verificar(b);
        Assert.Equal(2, ind.Count);
        Assert.All(ind, r => Assert.True(r.Integra, r.Error));
        Assert.Equal([false, true], ind.Select(r => r.CubreTodo));
        Assert.Equal([VerificadorIndependiente.OidSha256, VerificadorIndependiente.OidSha384], ind.Select(r => r.OidResumen));
        var campos = CrearMotor().Abrir(dos).CamposDeFirma;
        Assert.Equal(2, campos.Count);
        Assert.All(campos, f => Assert.True(f.Firmado));
        Assert.Equal([r1, r2], campos.Select(f => Redondear(f.Rectangulo!.Value)));
    }

    [Fact]
    public void Una_segunda_firma_visible_sobre_un_PDF_etiquetado_es_de_firma_aunque_la_estructura_cambie()
    {
        using var c1 = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.Rsa2048, "CN=Primera Persona, C=CU"));
        using var c2 = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.P384, "CN=Segunda Persona, C=CU"));
        var uno = e.Ruta("etiquetado-uno.pdf");
        var dos = e.Ruta("etiquetado-dos.pdf");
        var r2 = CajaPdf.DesdeTamano(320, 600, 200, 70);

        CrearMotor().Firmar(Peticion(e.PdfEtiquetado(), uno, c1));
        CrearMotor().Firmar(Peticion(uno, dos, c2, AlgoritmoHash.Sha384) with { Colocacion = new Colocacion(1, r2), AparienciaPng = Entorno.Png() });

        var ind = VerificadorIndependiente.Verificar(File.ReadAllBytes(dos));
        Assert.Equal(2, ind.Count);
        Assert.All(ind, r => Assert.True(r.Integra, r.Error));
        var revisiones = CrearMotor().Abrir(dos).Revisiones;
        Assert.Equal([TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Firma], revisiones.Select(r => r.Tipo));
    }

    [Fact]
    public void Una_revision_que_anade_una_firma_y_cambia_el_contenido_de_la_pagina_es_otro_cambio_y_no_de_firma()
    {
        using var c1 = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.Rsa2048, "CN=Primera Persona, C=CU"));
        using var c2 = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.Rsa2048, "CN=Segunda Persona, C=CU"));
        var uno = e.Ruta("firma-y-cambio-uno.pdf");
        var dos = e.Ruta("firma-y-cambio-dos.pdf");
        CrearMotor().Firmar(Peticion(e.Pdf(paginas: 1), uno, c1));

        File.WriteAllBytes(dos, Entorno.AnadirFirmaYCambioDePagina(File.ReadAllBytes(uno), datos => cms.Firmar(datos, c2, AlgoritmoHash.Sha256)));

        var ind = VerificadorIndependiente.Verificar(File.ReadAllBytes(dos));
        Assert.Equal(2, ind.Count);
        Assert.All(ind, r => Assert.True(r.Integra, r.Error));
        var doc = CrearMotor().Abrir(dos);
        Assert.Equal(2, doc.CamposDeFirma.Count);
        Assert.Equal([TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Otro], doc.Revisiones.Select(r => r.Tipo));
    }

    [Fact]
    public void Abrir_informa_del_nivel_DocMDP_de_una_certificacion()
    {
        var p1 = e.Ruta("p1.pdf");
        var p2 = e.Ruta("p2.pdf");
        Fixtures.CertificarSinCambios(e.Pdf(), p1);
        Fixtures.CertificarRellenarFormularios(e.Pdf("otro.pdf"), p2);

        Assert.Equal(NivelDocMdp.SinCambios, CrearMotor().Abrir(p1).DocMdp);
        Assert.Equal(NivelDocMdp.RellenarFormularios, CrearMotor().Abrir(p2).DocMdp);
    }

    [Fact]
    public void Si_el_callback_de_sello_falla_firma_sin_sello_y_lo_indica()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.P384));
        var destino = e.Ruta("sin-sello.pdf");
        AlgoritmoHash? pedido = null;

        var r = CrearMotor().Firmar(Peticion(e.Pdf(), destino, c, AlgoritmoHash.Sha384) with
        {
            SellarTiempo = (_, hash) =>
            {
                pedido = hash;
                throw new HttpRequestException("TSA de prueba sin conexión");
            },
        });

        Assert.False(r.ConSello);
        Assert.Equal(AlgoritmoHash.Sha384, pedido);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino)));
        Assert.True(ind.Integra, ind.Error);
        Assert.Empty(ind.AtributosNoFirmados);
    }

    [Theory]
    [InlineData(TipoClave.Rsa2048, AlgoritmoHash.Sha256, 32)]
    [InlineData(TipoClave.P384, AlgoritmoHash.Sha384, 48)]
    public void Con_el_callback_de_sello_la_firma_lleva_el_token_sobre_su_propia_firma_y_cabe_en_la_reserva(
        TipoClave tipo, AlgoritmoHash hash, int largoDeLaHuella)
    {
        using var pki = new PkiDePrueba();
        using var c = new Firmath.Infrastructure.Certificados.LectorPkcs12().Leer(pki.Hoja(tipo), CertificadosDePrueba.Contrasena).Certificado!;
        var tsa = pki.Tsa();
        var hora = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.AddMinutes(-2).ToUnixTimeSeconds());
        tsa.Hora = hora;
        var destino = e.Ruta("con-sello.pdf");
        var pedidos = new List<(int Largo, AlgoritmoHash Hash)>();

        var r = CrearMotor().Firmar(Peticion(e.Pdf(), destino, c, hash) with
        {
            SellarTiempo = (huella, h) =>
            {
                pedidos.Add((huella.Length, h));
                return tsa.Sellar(huella, h switch
                {
                    AlgoritmoHash.Sha384 => System.Security.Cryptography.HashAlgorithmName.SHA384,
                    AlgoritmoHash.Sha512 => System.Security.Cryptography.HashAlgorithmName.SHA512,
                    _ => System.Security.Cryptography.HashAlgorithmName.SHA256,
                });
            },
        });

        Assert.True(r.ConSello);
        Assert.Equal([(largoDeLaHuella, hash)], pedidos);
        var bytes = File.ReadAllBytes(destino);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(bytes));
        Assert.True(ind.Integra, ind.Error);
        Assert.Equal([OidSelloDeTiempo], ind.AtributosNoFirmados);
        var leida = CrearMotor().LeerFirma(destino, r.NombreDelCampo);
        var comprobacion = verificador.Comprobar(leida.BytesFirmados(bytes)!, leida.Cms);
        Assert.Equal(hora, comprobacion.HoraDelSello);
        Assert.Equal(tsa.Certificado.Thumbprint, comprobacion.CertificadoDeLaTsa!.Thumbprint);
    }

    private const string OidSelloDeTiempo = "1.2.840.113549.1.9.16.2.14";

    [Fact]
    public void Si_el_CMS_no_cabe_en_la_reserva_lanza_FirmaNoCabe_sin_exponer_excepciones_de_miPDFlib()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var peticion = new PeticionDeFirmaPdf(e.Pdf(), e.Ruta("no-cabe.pdf"), AlgoritmoHash.Sha256, _ => new byte[40_000])
        {
            CertificadoFirmante = c.Certificado.RawData,
        };

        var ex = Assert.Throws<PdfEngineException>(() => CrearMotor().Firmar(peticion));

        Assert.Equal(FalloPdf.FirmaNoCabe, ex.Fallo);
    }

    [Fact]
    public void Un_PDF_truncado_se_abre_pero_informa_de_que_se_reparo()
    {
        var sano = e.Pdf();
        var bytes = File.ReadAllBytes(sano);
        var truncado = e.Ruta("truncado.pdf");
        File.WriteAllBytes(truncado, bytes[..^40]);

        Assert.False(CrearMotor().Abrir(sano).Reparado);
        Assert.True(CrearMotor().Abrir(truncado).Reparado);
    }

    /// <summary>
    /// Como un PDF impreso desde Chrome: una entrada xref en uso con desplazamiento 0 para un objeto que no existe. iText
    /// reconstruye la xref (Reparado = true); miPDFlib lo tolera sin repararlo. Los dos lo abren entero y sin firmas.
    /// </summary>
    [Fact]
    public void Un_PDF_con_un_objeto_inexistente_en_la_xref_se_abre_entero_y_sin_firmas()
    {
        var doc = CrearMotor().Abrir(e.PdfConObjetoInexistente());

        Assert.Equal(2, doc.Paginas.Count);
        Assert.Empty(doc.CamposDeFirma);
    }

    /// <summary>
    /// Solo se exige Reparado: tras reconstruir la xref, miPDFlib sigue viendo el campo firmado, pero iText puede perder
    /// el formulario (y con él la firma). Por eso Core no se fía solo de los campos para saber si un reparado tiene firmas.
    /// </summary>
    [Fact]
    public void Un_PDF_firmado_y_truncado_se_abre_reparado()
    {
        var truncado = e.Ruta("firmado-truncado.pdf");
        File.WriteAllBytes(truncado, File.ReadAllBytes(FirmadoSencillo())[..^40]);

        Assert.True(CrearMotor().Abrir(truncado).Reparado);
    }

    [Fact]
    public void Sin_reescribir_un_PDF_reparado_no_se_firma()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());

        var ex = Assert.Throws<PdfEngineException>(() => CrearMotor().Firmar(Peticion(Danado("truncado"), e.Ruta("no.pdf"), c)));

        Assert.Equal(FalloPdf.Danado, ex.Fallo);
    }

    [Theory]
    [InlineData("truncado", false)]
    [InlineData("truncado", true)]
    [InlineData("objeto-inexistente", false)]
    [InlineData("objeto-inexistente", true)]
    public void Reescribiendo_un_PDF_reparado_sin_firmas_el_firmado_se_abre_sano_y_la_firma_cubre_todo_y_es_integra(string dano, bool visible)
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = Danado(dano);
        var antes = File.ReadAllBytes(original);
        var destino = e.Ruta("reparado-firmado.pdf");
        var rect = CajaPdf.DesdeTamano(72, 100, 200, 70);

        var r = CrearMotor().Firmar(Peticion(original, destino, c) with
        {
            ReescribirSiEstaReparado = true,
            Colocacion = visible ? new Colocacion(2, rect) : null,
            AparienciaPng = visible ? Entorno.Png() : null,
        });

        Assert.Equal(antes, File.ReadAllBytes(original));
        var doc = CrearMotor().Abrir(destino);
        Assert.False(doc.Reparado);
        Assert.Equal(2, doc.Paginas.Count);
        var campo = Assert.Single(doc.CamposDeFirma);
        Assert.Equal(r.NombreDelCampo, campo.Nombre);
        Assert.True(campo.Firmado);
        Assert.Equal(visible ? 2 : 0, campo.Pagina);
        if (visible) Assert.Equal(rect, Redondear(campo.Rectangulo!.Value));
        var bytes = File.ReadAllBytes(destino);
        var ind = Assert.Single(VerificadorIndependiente.Verificar(bytes));
        Assert.True(ind.Integra, ind.Error);
        Assert.True(ind.CubreTodo);
        var firma = CrearMotor().LeerFirma(destino, campo.Nombre);
        Assert.Equal(bytes.Length, firma.FinFirmado);
        Assert.True(Comprobar(destino, firma).Integra);
        Assert.All(doc.Revisiones, rev => Assert.True(rev.Fin <= firma.FinFirmado + 2, "No puede haber revisiones después de la firma."));
    }

    [Fact]
    public void Con_la_opcion_de_reescribir_un_PDF_sano_se_firma_incremental_como_siempre()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var original = e.Pdf();
        var antes = File.ReadAllBytes(original);
        var destino = e.Ruta("sano.pdf");

        CrearMotor().Firmar(Peticion(original, destino, c) with { ReescribirSiEstaReparado = true });

        var firmado = File.ReadAllBytes(destino);
        Assert.True(firmado.AsSpan(0, antes.Length).SequenceEqual(antes), "El firmado debe empezar con los bytes del original.");
        Assert.True(Assert.Single(VerificadorIndependiente.Verificar(firmado)).Integra);
    }

    [Theory]
    [InlineData(AlgoritmoDeCifrado.Aes256)]
    [InlineData(AlgoritmoDeCifrado.Aes128)]
    [InlineData(AlgoritmoDeCifrado.Rc4)]
    public void Un_PDF_cifrado_se_abre_con_la_contrasena_de_usuario_e_informa_de_que_esta_cifrado(AlgoritmoDeCifrado algoritmo)
    {
        var cifrado = e.Ruta("cifrado.pdf");
        Fixtures.Cifrar(e.Pdf(), cifrado, algoritmo);

        var doc = CrearMotor().Abrir(cifrado, Fixtures.ContrasenaDeUsuario);

        Assert.True(doc.Cifrado);
        Assert.Equal(2, doc.Paginas.Count);
        Assert.False(CrearMotor().Abrir(e.Pdf("claro.pdf")).Cifrado);
        Assert.Equal(FalloPdf.Protegido, Assert.Throws<PdfEngineException>(() => CrearMotor().Abrir(cifrado)).Fallo);
        Assert.Equal(FalloPdf.ContrasenaIncorrecta, Assert.Throws<PdfEngineException>(() => CrearMotor().Abrir(cifrado, "otra")).Fallo);
    }

    [Fact]
    public void Opens_a_pdf_encrypted_by_another_tool_with_the_user_password_and_reports_it_as_encrypted()
    {
        var doc = CrearMotor().Abrir(Fixtures.ThirdPartyEncryptedPdf, Fixtures.ThirdPartyUserPassword);

        Assert.True(doc.Cifrado);
        Assert.Single(doc.Paginas);
    }

    [Fact]
    public void Signs_a_pdf_encrypted_by_another_tool_and_reads_back_the_returned_field()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var destination = e.Ruta("third-party-signed.pdf");

        var result = CrearMotor().Firmar(Peticion(Fixtures.ThirdPartyEncryptedPdf, destination, c) with
        {
            ContrasenaPdf = Fixtures.ThirdPartyUserPassword,
            Colocacion = new Colocacion(1, CajaPdf.DesdeTamano(72, 100, 200, 70)),
            AparienciaPng = Entorno.Png(),
        });

        var signature = CrearMotor().LeerFirma(destination, result.NombreDelCampo, Fixtures.ThirdPartyUserPassword);
        Assert.True(Comprobar(destination, signature).Integra);

        // Lo que FirmarDocumento.EsCorrecto exige del archivo firmado, además del campo leído.
        var signed = File.ReadAllBytes(destination);
        var original = File.ReadAllBytes(Fixtures.ThirdPartyEncryptedPdf);
        Assert.True(signed.AsSpan(0, original.Length).SequenceEqual(original), "El firmado debe empezar con los bytes del original.");
        Assert.Equal((long)signed.Length, signature.FinFirmado);
        var reopened = CrearMotor().Abrir(destination, Fixtures.ThirdPartyUserPassword);
        Assert.False(reopened.Reparado);
        Assert.True(reopened.Cifrado);
        Assert.Equal(FalloPdf.Protegido, Assert.Throws<PdfEngineException>(() => CrearMotor().Abrir(destination)).Fallo);
    }

    [Fact]
    public void Decrypts_a_pdf_to_memory_that_opens_without_a_password_with_the_same_pages()
    {
        var engine = CrearMotor();
        var copy = engine.DecryptToMemory(Fixtures.ThirdPartyEncryptedPdf, Fixtures.ThirdPartyUserPassword);
        var path = e.Ruta("decrypted.pdf");
        File.WriteAllBytes(path, copy);

        var doc = engine.Abrir(path);

        Assert.False(doc.Cifrado);
        Assert.Equal(engine.Abrir(Fixtures.ThirdPartyEncryptedPdf, Fixtures.ThirdPartyUserPassword).Paginas.Count, doc.Paginas.Count);
    }

    [Theory]
    [InlineData("", new[] { TipoDeRevision.Original })]
    [InlineData("firma", new[] { TipoDeRevision.Original, TipoDeRevision.Firma })]
    [InlineData("firma firma", new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Firma })]
    [InlineData("firma metadatos", new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Metadatos })]
    [InlineData("firma dss", new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Dss })]
    [InlineData("firma sello", new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.SelloDeDocumento })]
    [InlineData("firma pagina", new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Otro })]
    [InlineData("firma pagina dss", new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Otro, TipoDeRevision.Dss })]
    [InlineData("firma metadatos firma dss sello",
        new[] { TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Metadatos, TipoDeRevision.Firma, TipoDeRevision.Dss, TipoDeRevision.SelloDeDocumento })]
    public void Abrir_informa_del_tipo_de_cambio_de_cada_revision(string pasos, TipoDeRevision[] esperado)
    {
        var ruta = Aplicar(e.Pdf(), pasos);

        var revisiones = CrearMotor().Abrir(ruta).Revisiones;

        Assert.Equal(esperado, revisiones.Select(r => r.Tipo));
        Assert.Equal(Enumerable.Range(1, esperado.Length), revisiones.Select(r => r.Numero));
        Assert.Equal(new FileInfo(ruta).Length, revisiones[^1].Fin);
        Assert.Equal(revisiones.Select(r => r.Fin).Order(), revisiones.Select(r => r.Fin));
    }

    [Fact]
    public void LeerFirma_devuelve_el_ByteRange_el_CMS_y_el_SubFilter_de_una_firma_PAdES()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12(TipoClave.P384));
        var destino = e.Ruta("firmado.pdf");
        var hora = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        CrearMotor().Firmar(Peticion(e.Pdf(), destino, c, AlgoritmoHash.Sha384) with { HoraDeclarada = hora });
        var campo = Assert.Single(CrearMotor().Abrir(destino).CamposDeFirma);

        var firma = CrearMotor().LeerFirma(destino, campo.Nombre);

        Assert.Equal(FirmaPdfLeida.SubFilterPades, firma.SubFilter);
        Assert.Equal(0, firma.RangoDeBytes[0]);
        Assert.Equal(new FileInfo(destino).Length, firma.FinFirmado);
        Assert.Equal(hora, firma.HoraDeclarada);
        var comprobacion = Comprobar(destino, firma);
        Assert.True(comprobacion.Integra);
        Assert.Equal(AlgoritmoHash.Sha384, comprobacion.Hash);
        Assert.Equal(c.Certificado.Thumbprint, comprobacion.Firmante!.Thumbprint);
    }

    [Fact]
    public void LeerFirma_reconoce_una_firma_PKCS7_de_otra_herramienta()
    {
        using var xetid = CertificadosDePrueba.Cargar(CertificadosDePrueba.Pkcs12(TipoClave.Rsa2048, "CN=Firmante XETID, C=CU"));
        var destino = e.Ruta("pkcs7.pdf");
        var hora = new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
        Fixtures.FirmarPkcs7(e.Pdf(), destino, xetid, hora);

        var firma = CrearMotor().LeerFirma(destino, Assert.Single(CrearMotor().Abrir(destino).CamposDeFirma).Nombre);

        Assert.Equal(FirmaPdfLeida.SubFilterPkcs7, firma.SubFilter);
        Assert.Equal(hora, firma.HoraDeclarada);
        var comprobacion = Comprobar(destino, firma);
        Assert.True(comprobacion.Integra);
        Assert.Equal(hora, comprobacion.HoraFirmada);
    }

    [Theory]
    [InlineData(AlgoritmoDeCifrado.Aes256)]
    [InlineData(AlgoritmoDeCifrado.Aes128)]
    [InlineData(AlgoritmoDeCifrado.Rc4)]
    public void Firma_y_lee_la_firma_de_un_PDF_cifrado_con_la_contrasena_de_usuario(AlgoritmoDeCifrado algoritmo)
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var cifrado = e.Ruta("cifrado.pdf");
        var destino = e.Ruta("cifrado-firmado.pdf");
        Fixtures.Cifrar(e.Pdf(), cifrado, algoritmo);

        CrearMotor().Firmar(Peticion(cifrado, destino, c) with { ContrasenaPdf = Fixtures.ContrasenaDeUsuario });

        var doc = CrearMotor().Abrir(destino, Fixtures.ContrasenaDeUsuario);
        Assert.True(doc.Cifrado);
        Assert.Equal([TipoDeRevision.Original, TipoDeRevision.Firma], doc.Revisiones.Select(r => r.Tipo));
        var firma = CrearMotor().LeerFirma(destino, Assert.Single(doc.CamposDeFirma).Nombre, Fixtures.ContrasenaDeUsuario);
        Assert.True(Comprobar(destino, firma).Integra);
        Assert.Equal(FalloPdf.Protegido, Assert.Throws<PdfEngineException>(() => CrearMotor().Abrir(destino)).Fallo);
    }

    [Fact]
    public void Un_byte_cambiado_dentro_del_ByteRange_no_cambia_lo_que_se_lee_pero_la_firma_deja_de_ser_integra()
    {
        var firmado = FirmadoSencillo();
        var bytes = File.ReadAllBytes(firmado);
        var antes = CrearMotor().LeerFirma(firmado, CampoUnico(firmado));
        int i = System.Text.Encoding.Latin1.GetString(bytes).IndexOf(Entorno.Marcador, StringComparison.Ordinal);
        bytes[i] = (byte)'X';
        var manipulado = e.Ruta("manipulado.pdf");
        File.WriteAllBytes(manipulado, bytes);

        var despues = CrearMotor().LeerFirma(manipulado, CampoUnico(manipulado));

        Assert.Equal(antes.RangoDeBytes, despues.RangoDeBytes);
        Assert.Equal(antes.Cms, despues.Cms);
        Assert.False(Comprobar(manipulado, despues).Integra);
    }

    [Fact]
    public void Cambiar_el_relleno_de_Contents_no_rompe_la_firma()
    {
        var firmado = FirmadoSencillo();
        var bytes = File.ReadAllBytes(firmado);
        var firma = CrearMotor().LeerFirma(firmado, CampoUnico(firmado));
        int ultimoHex = (int)firma.RangoDeBytes[2] - 2;
        Assert.Equal((byte)'0', bytes[ultimoHex]);
        bytes[ultimoHex] = (byte)'F';
        var relleno = e.Ruta("relleno.pdf");
        File.WriteAllBytes(relleno, bytes);

        var leida = CrearMotor().LeerFirma(relleno, CampoUnico(relleno));

        Assert.True(Comprobar(relleno, leida).Integra);
    }

    [Fact]
    public void Con_una_revision_anadida_la_firma_sigue_integra_pero_no_cubre_todo_el_archivo()
    {
        var firmado = FirmadoSencillo();
        var conRevision = e.Ruta("con-revision.pdf");
        File.WriteAllBytes(conRevision, Entorno.AnadirRevisionDeMetadatos(File.ReadAllBytes(firmado)));

        var firma = CrearMotor().LeerFirma(conRevision, CampoUnico(conRevision));

        Assert.Equal(new FileInfo(firmado).Length, firma.FinFirmado);
        Assert.True(firma.FinFirmado < new FileInfo(conRevision).Length);
        Assert.True(Comprobar(conRevision, firma).Integra);
        Assert.Equal(TipoDeRevision.Metadatos, CrearMotor().Abrir(conRevision).Revisiones[^1].Tipo);
    }

    [Fact]
    public void Una_firma_sobre_una_certificacion_P2_es_otra_revision_de_firma_y_las_dos_se_leen()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var certificado = e.Ruta("p2.pdf");
        var destino = e.Ruta("p2-firmado.pdf");
        Fixtures.CertificarRellenarFormularios(e.Pdf(), certificado);

        CrearMotor().Firmar(Peticion(certificado, destino, c));

        var doc = CrearMotor().Abrir(destino);
        Assert.Equal(NivelDocMdp.RellenarFormularios, doc.DocMdp);
        Assert.Equal([TipoDeRevision.Original, TipoDeRevision.Firma, TipoDeRevision.Firma], doc.Revisiones.Select(r => r.Tipo));
        Assert.Equal(2, doc.CamposDeFirma.Count);
        Assert.All(doc.CamposDeFirma, campo => Assert.True(Comprobar(destino, CrearMotor().LeerFirma(destino, campo.Nombre)).Integra));
    }

    private ComprobacionDeCms Comprobar(string ruta, FirmaPdfLeida firma)
    {
        var firmados = firma.BytesFirmados(File.ReadAllBytes(ruta));
        return firmados is null ? ComprobacionDeCms.NoIntegra : verificador.Comprobar(firmados, firma.Cms);
    }

    private string FirmadoSencillo()
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var destino = e.Ruta("sencillo.pdf");
        CrearMotor().Firmar(Peticion(e.Pdf(), destino, c));
        return destino;
    }

    /// <summary>Un PDF sin firmas de 2 páginas con el daño pedido: «truncado» (sin trailer) u «objeto-inexistente».</summary>
    private string Danado(string dano)
    {
        if (dano == "objeto-inexistente") return e.PdfConObjetoInexistente();
        var truncado = e.Ruta("truncado.pdf");
        File.WriteAllBytes(truncado, Entorno.PdfMinimo()[..^40]);
        return truncado;
    }

    private string CampoUnico(string ruta) => Assert.Single(CrearMotor().Abrir(ruta).CamposDeFirma).Nombre;

    /// <summary>Aplica en orden los pasos («firma», «metadatos», «dss», «sello», «pagina») y devuelve la ruta final.</summary>
    private string Aplicar(string origen, string pasos)
    {
        using var c = Abrir(CertificadosDePrueba.Pkcs12());
        var tsa = new TsaDePrueba();
        var actual = origen;
        int n = 0;
        foreach (var paso in pasos.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var siguiente = e.Ruta($"paso-{++n}-{paso}.pdf");
            switch (paso)
            {
                case "firma": CrearMotor().Firmar(Peticion(actual, siguiente, c)); break;
                case "metadatos": File.WriteAllBytes(siguiente, Entorno.AnadirRevisionDeMetadatos(File.ReadAllBytes(actual))); break;
                case "dss": Fixtures.AnadirDss(actual, siguiente); break;
                case "sello": Fixtures.AnadirSelloDeDocumento(actual, siguiente, tsa); break;
                case "pagina": Fixtures.CambiarContenidoDePagina(actual, siguiente); break;
                default: throw new ArgumentException(paso, nameof(pasos));
            }
            actual = siguiente;
        }
        return actual;
    }

    private static CajaPdf Redondear(CajaPdf r) =>
        new(Math.Round(r.Izquierda, 2), Math.Round(r.Abajo, 2), Math.Round(r.Derecha, 2), Math.Round(r.Arriba, 2));

    private static CertificadoAbierto Abrir(byte[] pkcs12)
    {
        var c = CertificadosDePrueba.Cargar(pkcs12);
        return new CertificadoAbierto(c, []);
    }
}

public sealed class ContratoDeMiPdfEngine : ContratoDelMotorPdf
{
    protected override IPdfEngine CrearMotor() => new MiPdf.MiPdfEngine();
}

public sealed class ContratoDeITextPdfEngine : ContratoDelMotorPdf
{
    protected override IPdfEngine CrearMotor() => new IText.ITextPdfEngine();
}
