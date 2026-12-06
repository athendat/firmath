// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Pdf;

/// <summary>
/// Puerto del motor PDF (ADR 0003). Solo informa de hechos y ejecuta operaciones
/// de bajo nivel; las decisiones de FIRMATH viven en los casos de uso de Core.
/// Los fallos se comunican con <see cref="PdfEngineException"/>.
/// </summary>
public interface IPdfEngine
{
    /// <summary>
    /// Lee la estructura del PDF: páginas con su geometría, campos de firma, nivel DocMDP, si está cifrado, si se
    /// reparó al abrirlo y sus revisiones con el tipo de cambio de cada una.
    /// </summary>
    DocumentoPdf Abrir(string ruta, string? contrasenaPdf = null);

    /// <summary>Lee el /ByteRange, el CMS y el /SubFilter del campo de firma <paramref name="campo"/>, que debe estar firmado.</summary>
    FirmaPdfLeida LeerFirma(string ruta, string campo, string? contrasenaPdf = null);

    /// <summary>
    /// Escribe en <see cref="PeticionDeFirmaPdf.RutaDestino"/> el original con una revisión incremental que contiene
    /// la firma (o, con <see cref="PeticionDeFirmaPdf.ReescribirSiEstaReparado"/> y un original reparado, el documento
    /// reescrito completo con la firma). El CMS lo construye el llamador mediante <see cref="PeticionDeFirmaPdf.FirmarCms"/>.
    /// </summary>
    ResultadoDeFirmaPdf Firmar(PeticionDeFirmaPdf peticion);

    /// <summary>
    /// Devuelve en memoria una copia sin cifrado del PDF cifrado <paramref name="path"/>, abierta con
    /// <paramref name="pdfPassword"/>, para que el visor de páginas (que no admite algunos cifrados de terceros) la
    /// pueda dibujar. La copia nunca se escribe en disco: quien la pide decide qué hacer con los bytes.
    /// </summary>
    byte[] DecryptToMemory(string path, string pdfPassword);
}
