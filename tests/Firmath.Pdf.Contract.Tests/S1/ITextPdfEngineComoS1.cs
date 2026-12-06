// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;
using Firmath.Pdf.IText;

namespace Firmath.Core.Tests;

/// <summary>
/// Las pruebas S1 de Core (tickets 02 a 04) declaran <c>new MiPdfEngine()</c>. En este proyecto se compilan otra vez y,
/// como este tipo está en su propio espacio de nombres, el nombre se resuelve aquí antes que en <c>Firmath.Pdf.MiPdf</c>:
/// las mismas pruebas corren con <see cref="ITextPdfEngine"/>. Filtrar: <c>FullyQualifiedName~Firmath.Core.Tests</c>.
/// </summary>
internal sealed class MiPdfEngine : IPdfEngine
{
    private readonly ITextPdfEngine motor = new();

    public DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null) => motor.Abrir(ruta, contrasenaPdf);

    public FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null) => motor.LeerFirma(ruta, campo, contrasenaPdf);

    public ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion) => motor.Firmar(peticion);

    public byte[] DecryptToMemory(string path, string pdfPassword) => motor.DecryptToMemory(path, pdfPassword);
}
