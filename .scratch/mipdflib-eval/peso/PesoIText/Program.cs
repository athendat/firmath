// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

// App mínima para medir el peso publicado de iText 9.8 + adaptador BouncyCastle.
using var ms = new MemoryStream();
using (var pdf = new iText.Kernel.Pdf.PdfDocument(new iText.Kernel.Pdf.PdfWriter(ms))) pdf.AddNewPage();
Console.WriteLine($"iText OK {ms.ToArray().Length} bytes, {typeof(iText.Signatures.PdfPadesSigner).Name}, {typeof(iText.Bouncycastle.X509.X509CertificateBC).Name}");
