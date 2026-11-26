// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;
using System.Text;

using Firmath.Core.Firma;

using MiPdf;
using MiPdf.Rendering;

namespace Firmath.Pdf.Contract.Tests;

/// <summary>
/// Ayudas de la batería que no dependen del motor bajo prueba: dibujar una página (con el renderizador de miPDFlib,
/// solo como observador) y escribir a mano revisiones con campos de firma vacíos.
/// </summary>
internal static class Dibujo
{
    /// <summary>
    /// Dibuja la página 1 a 72 ppp (1 px = 1 pt de la vista) y cuenta los píxeles del azul de <see cref="Pruebas.Comun.Entorno.Png()"/>
    /// dentro y fuera del área (con 2 px de margen), y la x media de los de dentro.
    /// </summary>
    public static (int Dentro, int Fuera, double CentroX) Azules(string ruta, AreaEnPagina area)
    {
        using var doc = PdfDocument.Open(ruta);
        var img = PdfRenderer.Render(doc.GetPage(1), new PdfRenderOptions { Dpi = 72 });
        int dentro = 0, fuera = 0;
        double sumaX = 0;
        for (int y = 0; y < img.Height; y++)
        {
            for (int x = 0; x < img.Width; x++)
            {
                int i = ((y * img.Width) + x) * 4;
                byte r = img.Rgba[i], g = img.Rgba[i + 1], b = img.Rgba[i + 2];
                if (!(b > r + 40 && b > g + 20)) continue;
                bool en = x >= area.X - 2 && x <= area.Derecha + 2 && y >= area.Y - 2 && y <= area.Abajo + 2;
                if (en)
                {
                    dentro++;
                    sumaX += x;
                }
                else
                {
                    fuera++;
                }
            }
        }
        return (dentro, fuera, dentro == 0 ? double.NaN : sumaX / dentro);
    }

    /// <summary>
    /// Añade al PDF de <see cref="Pruebas.Comun.Entorno.PdfMinimo"/> (catálogo 1, páginas 5 y 7) una revisión escrita a mano con
    /// dos campos de firma vacíos: «Vacio1» en la página 1 con /P y «Vacio2» en la página 2 sin /P (solo en sus /Annots).
    /// </summary>
    public static byte[] AnadirCamposDeFirmaVacios(byte[] pdf)
    {
        var inv = CultureInfo.InvariantCulture;
        var texto = Encoding.Latin1.GetString(pdf);
        long prev = long.Parse(System.Text.RegularExpressions.Regex.Matches(texto, @"startxref\s+(\d+)")[^1].Groups[1].Value, inv);
        int size = System.Text.RegularExpressions.Regex.Matches(texto, @"/Size\s+(\d+)").Max(m => int.Parse(m.Groups[1].Value, inv));
        int campo1 = size, campo2 = size + 1;
        var paginaComun = "/Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 3 0 R >> >>";
        var objetos = new List<(int Numero, string Cuerpo)>
        {
            (1, $"<< /Type /Catalog /Pages 2 0 R /AcroForm << /Fields [{campo1} 0 R {campo2} 0 R] /SigFlags 1 >> >>"),
            (5, $"<< {paginaComun} /Contents 6 0 R /Annots [{campo1} 0 R] >>"),
            (7, $"<< {paginaComun} /Contents 8 0 R /Annots [{campo2} 0 R] >>"),
            (campo1, "<< /Type /Annot /Subtype /Widget /FT /Sig /T (Vacio1) /Rect [100 200 300 260] /F 4 /P 5 0 R >>"),
            (campo2, "<< /Type /Annot /Subtype /Widget /FT /Sig /T (Vacio2) /Rect [150 100 50 50] /F 4 >>"),
        };
        var sb = new StringBuilder();
        if (!texto.EndsWith('\n')) sb.Append('\n');
        var offsets = new Dictionary<int, int>();
        foreach (var (numero, cuerpo) in objetos)
        {
            offsets[numero] = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
            sb.Append(inv, $"{numero} 0 obj\n{cuerpo}\nendobj\n");
        }
        int xref = pdf.Length + Encoding.Latin1.GetByteCount(sb.ToString());
        sb.Append("xref\n0 1\n0000000000 65535 f \n");
        foreach (var numero in offsets.Keys.Order()) sb.Append(inv, $"{numero} 1\n{offsets[numero]:D10} 00000 n \n");
        sb.Append(inv, $"trailer\n<< /Size {size + 2} /Root 1 0 R /Info 4 0 R /Prev {prev} >>\nstartxref\n{xref}\n%%EOF\n");
        return [.. pdf, .. Encoding.Latin1.GetBytes(sb.ToString())];
    }
}
