using Firmath.Core.Pdf;

namespace Firmath.Pdf.MiPdf;

/// <summary>
/// Motor PDF basado en miPDFlib (ADR 0001). Sus operaciones llegan con el ticket 02;
/// ningún tipo de miPDFlib aparece en su superficie pública (ADR 0003).
/// </summary>
public sealed class MiPdfEngine : IPdfEngine;
