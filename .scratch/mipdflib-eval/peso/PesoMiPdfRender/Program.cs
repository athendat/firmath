// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

// App mínima: miPDFlib + miPDFlib.Rendering.
var d = MiPdf.PdfDocument.Create(); d.AddPage();
var img = MiPdf.Rendering.PdfRenderer.Render(d.GetPage(1));
Console.WriteLine($"miPDFlib.Rendering OK {img.Width}x{img.Height}");
