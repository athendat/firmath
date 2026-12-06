// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Buffers.Binary;

using Firmath.Pdf.IText;
using Firmath.Pruebas.Comun;

namespace Firmath.Windows.Common.Tests;

/// <summary>Windows.Data.Pdf real sobre PDF de prueba generados aquí.</summary>
public sealed class RenderizadorDePaginasWindowsTests : IDisposable
{
    private readonly Entorno _entorno = new();
    private readonly RenderizadorDePaginasWindows _renderizador = new(new ITextPdfEngine());

    public void Dispose()
    {
        _renderizador.Dispose();
        _entorno.Dispose();
    }

    private static (int Ancho, int Alto) TamanoDe(byte[] png)
    {
        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], png[..8]);
        return (BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)));
    }

    [Fact]
    public async Task Dibuja_la_pagina_pedida_como_PNG_con_el_ancho_pedido_y_su_proporcion()
    {
        var pdf = _entorno.Pdf(paginas: 3);

        var png = await _renderizador.RenderizarPngAsync(pdf, null, 3, 306);

        // 612 × 792 pt a 306 px de ancho: 396 px de alto.
        Assert.Equal((306, 396), TamanoDe(png));
    }

    [Fact]
    public async Task Una_pagina_girada_sale_con_el_ancho_y_el_alto_cambiados()
    {
        var pdf = _entorno.Pdf(paginas: 1, rotacion: 90);

        var png = await _renderizador.RenderizarPngAsync(pdf, null, 1, 396);

        Assert.Equal((396, 306), TamanoDe(png));
    }

    [Fact]
    public async Task Abre_un_PDF_cifrado_con_su_contrasena_y_sin_ella_falla()
    {
        var cifrado = _entorno.Ruta("cifrado.pdf");
        Fixtures.Cifrar(_entorno.Pdf(), cifrado, AlgoritmoDeCifrado.Aes128);

        var png = await _renderizador.RenderizarPngAsync(cifrado, Fixtures.ContrasenaDeUsuario, 1, 100);

        Assert.Equal(100, TamanoDe(png).Ancho);
        await Assert.ThrowsAnyAsync<Exception>(() => new RenderizadorDePaginasWindows(new ITextPdfEngine()).RenderizarPngAsync(cifrado, null, 1, 100));
    }

    /// <summary>Píxeles con algún canal por debajo de 250: lo que no es blanco de papel.</summary>
    private static async Task<int> PixelesNoBlancosAsync(byte[] png)
    {
        using var flujo = new MemoryStream(png).AsRandomAccessStream();
        var decodificador = await global::Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(flujo).AsTask();
        var pixeles = (await decodificador.GetPixelDataAsync(
            global::Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8,
            global::Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied,
            new global::Windows.Graphics.Imaging.BitmapTransform(),
            global::Windows.Graphics.Imaging.ExifOrientationMode.IgnoreExifOrientation,
            global::Windows.Graphics.Imaging.ColorManagementMode.DoNotColorManage).AsTask()).DetachPixelData();
        int nonWhite = 0;
        for (int i = 0; i + 3 < pixeles.Length; i += 4)
        {
            if (pixeles[i] < 250 || pixeles[i + 1] < 250 || pixeles[i + 2] < 250) nonWhite++;
        }
        return nonWhite;
    }

    [Fact]
    public async Task Renders_a_pdf_encrypted_by_another_tool_with_visible_content()
    {
        var png = await _renderizador.RenderizarPngAsync(Fixtures.ThirdPartyEncryptedPdf, Fixtures.ThirdPartyPassword, 1, 300);

        Assert.True(await PixelesNoBlancosAsync(png) > 0, "La página sale en blanco.");
    }

    [Fact]
    public async Task Una_pagina_que_no_existe_falla()
    {
        var pdf = _entorno.Pdf(paginas: 1);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _renderizador.RenderizarPngAsync(pdf, null, 2, 100));
    }
}
