// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Infrastructure.Firma;
using Firmath.Pdf.MiPdf;
using Firmath.Pruebas.Comun;

namespace Firmath.Core.Tests;

/// <summary>S1 de la colocación recordada: ColocarFirma y FirmarDocumento con el motor real y un almacén en memoria.</summary>
public sealed class ColocacionRecordadaTests : IDisposable
{
    private static readonly AreaEnPagina Area = new(72, 100, 200, 70);

    private readonly Entorno e = new();
    private readonly MiPdfEngine motor = new();
    private readonly AlmacenDeColocacionEnMemoria almacen = new();
    private readonly ColocarFirma colocar;

    public ColocacionRecordadaTests() => colocar = new ColocarFirma(almacen);

    public void Dispose() => e.Dispose();

    private FirmarDocumento Firmador() =>
        new(motor, new FirmanteCmsCades(), new VerificadorDeCms(), new TsaQueNoSeUsa(), new RelojFijo(), almacen, new RevocacionDePrueba());

    private Colocacion Colocar(string original, int pagina) =>
        colocar.Ejecutar(motor.Abrir(original), pagina, Area).Colocacion!;

    private string Firmar(string original, string destino, Colocacion colocacion, bool recordar)
    {
        using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;
        var r = Firmador().Ejecutar(new SolicitudDeFirma(original, destino, c)
        {
            Colocacion = colocacion,
            AparienciaPng = Entorno.Png(),
            RecordarColocacion = recordar,
        });
        Assert.Null(r.Error);
        return r.RutaDelFirmado!;
    }

    [Fact]
    public void Mismo_documento_propone_la_colocacion_que_se_firmo()
    {
        var original = e.Pdf(paginas: 2);
        var colocacion = Colocar(original, 2);
        Firmar(original, e.Ruta("uno.pdf"), colocacion, recordar: true);

        Assert.Equal(colocacion, colocar.Recordada(motor.Abrir(original), recordarColocacion: true));
    }

    [Fact]
    public void Con_distinto_numero_de_paginas_no_propone_nada()
    {
        var original = e.Pdf(paginas: 2);
        Firmar(original, e.Ruta("uno.pdf"), Colocar(original, 1), recordar: true);

        var tresPaginas = e.Pdf("tres.pdf", paginas: 3);

        Assert.Null(colocar.Recordada(motor.Abrir(tresPaginas), recordarColocacion: true));
    }

    [Fact]
    public void Con_distinto_tamano_de_pagina_no_propone_nada()
    {
        var original = e.Pdf(paginas: 1);
        Firmar(original, e.Ruta("uno.pdf"), Colocar(original, 1), recordar: true);

        // CropBox más pequeño: la misma página, con otro tamaño.
        var otroTamano = e.Pdf("otro.pdf", paginas: 1, cropBox: (50, 100, 562, 742));

        Assert.Null(colocar.Recordada(motor.Abrir(otroTamano), recordarColocacion: true));
    }

    [Fact]
    public void Con_distinta_rotacion_y_mismo_tamano_visible_no_propone_nada()
    {
        // Las dos páginas se ven de 612×792, pero una está girada 180°: la colocación guardada caería al revés.
        var original = e.Pdf(paginas: 1);
        Firmar(original, e.Ruta("uno.pdf"), Colocar(original, 1), recordar: true);

        var girada = e.Pdf("girada.pdf", paginas: 1, rotacion: 180);

        Assert.Null(colocar.Recordada(motor.Abrir(girada), recordarColocacion: true));
    }

    [Fact]
    public void Con_el_ajuste_apagado_no_propone_ni_guarda()
    {
        var original = e.Pdf(paginas: 1);
        Firmar(original, e.Ruta("primera.pdf"), Colocar(original, 1), recordar: true);
        var guardada = almacen.Leer();

        Firmar(original, e.Ruta("apagado.pdf"), new Colocacion(1, new CajaPdf(10, 10, 60, 40)), recordar: false);

        Assert.Equal(guardada, almacen.Leer());
        Assert.Null(colocar.Recordada(motor.Abrir(original), recordarColocacion: false));
    }

    [Fact]
    public void Solo_guarda_la_ultima_colocacion()
    {
        var original = e.Pdf(paginas: 2);
        Firmar(original, e.Ruta("uno.pdf"), Colocar(original, 1), recordar: true);
        var segunda = Colocar(original, 2);
        Firmar(original, e.Ruta("dos.pdf"), segunda, recordar: true);

        Assert.Equal(segunda, almacen.Leer()!.Colocacion);
        Assert.Equal(2, almacen.Leer()!.NumeroDePaginas);
    }
}
