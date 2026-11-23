// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;

namespace Firmath.Core.Firma;

/// <summary>Por qué no se puede colocar la firma, sin textos de interfaz.</summary>
public enum ErrorDeColocacion
{
    /// <summary>El documento tiene una certificación DocMDP P=1.</summary>
    NoAdmiteMasFirmas,

    EncimaDeOtraFirma,
    PaginaInexistente,
    AreaVacia,
}

/// <summary>Con <see cref="Error"/> null la colocación es válida; <see cref="Colocacion"/> es null en una firma invisible.</summary>
public sealed record ResultadoDeColocacion(Colocacion? Colocacion, ErrorDeColocacion? Error);

/// <summary>
/// Caso de uso ColocarFirma: valida dónde va la firma en un documento abierto y convierte el área de la vista
/// al espacio de usuario del PDF.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Caso de uso que se inyecta; Ejecutar e Invisible no usan la colocación recordada.")]
public sealed class ColocarFirma(IColocacionRecordadaStore recordadas)
{
    /// <summary>Diferencia máxima, en puntos, para considerar que dos páginas miden lo mismo.</summary>
    private const double TolerenciaDeTamano = 0.5;

    /// <summary>
    /// La colocación recordada, si el ajuste está encendido y sirve en este documento: mismo número de páginas y mismo
    /// tamaño y el mismo giro en la página recordada. Si no, null. No comprueba el solapamiento: eso lo hace <see cref="Ejecutar"/>.
    /// </summary>
    public Colocacion? Recordada(DocumentoPdf documento, bool recordarColocacion)
    {
        ArgumentNullException.ThrowIfNull(documento);
        if (!recordarColocacion || documento.DocMdp == NivelDocMdp.SinCambios) return null;
        var guardada = recordadas.Leer();
        if (guardada is null || documento.Paginas.Count != guardada.NumeroDePaginas) return null;

        var pagina = documento.Paginas.FirstOrDefault(p => p.Numero == guardada.Colocacion.Pagina);
        if (pagina is null) return null;
        var geometria = GeometriaPagina.De(pagina);
        var (ancho, alto) = geometria.Tamano;
        bool mismoTamano = Math.Abs(ancho - guardada.AnchoPagina) <= TolerenciaDeTamano && Math.Abs(alto - guardada.AltoPagina) <= TolerenciaDeTamano;
        bool mismoGiro = geometria.Giro == guardada.Rotacion;
        return mismoTamano && mismoGiro ? guardada.Colocacion : null;
    }

    /// <summary>
    /// La regla de ADR 0003 «no firmar encima de otra firma»: el área de la firma nueva, que viene en espacio de usuario
    /// del PDF, se superpone con la de una firma del documento en la misma página.
    /// </summary>
    internal static bool EstaEncimaDeOtraFirma(DocumentoPdf documento, Colocacion colocacion)
    {
        var pagina = documento.Paginas.FirstOrDefault(p => p.Numero == colocacion.Pagina);
        if (pagina is null) return false;
        var geometria = GeometriaPagina.De(pagina);
        return EstaEncimaDeOtraFirma(documento, colocacion.Pagina, geometria, geometria.AVista(colocacion.Rectangulo));
    }

    private static bool EstaEncimaDeOtraFirma(DocumentoPdf documento, int pagina, GeometriaPagina geometria, AreaEnPagina area) =>
        documento.CamposDeFirma.Any(c => c.Pagina == pagina && c.Rectangulo is { } r && geometria.AVista(r).SeSuperpone(area));

    /// <summary>Firma visible en <paramref name="pagina"/> (1..n), con el área tal como se ve la página.</summary>
    public ResultadoDeColocacion Ejecutar(DocumentoPdf documento, int pagina, AreaEnPagina area)
    {
        ArgumentNullException.ThrowIfNull(documento);
        if (documento.DocMdp == NivelDocMdp.SinCambios) return new(null, ErrorDeColocacion.NoAdmiteMasFirmas);
        var datos = documento.Paginas.FirstOrDefault(p => p.Numero == pagina);
        if (datos is null) return new(null, ErrorDeColocacion.PaginaInexistente);
        if (area.Vacia) return new(null, ErrorDeColocacion.AreaVacia);

        var geometria = GeometriaPagina.De(datos);
        if (EstaEncimaDeOtraFirma(documento, pagina, geometria, area)) return new(null, ErrorDeColocacion.EncimaDeOtraFirma);

        return new(new Colocacion(pagina, geometria.AUsuario(area)), null);
    }

    /// <summary>Firma invisible: solo se comprueba que el documento admita más firmas.</summary>
    public ResultadoDeColocacion Invisible(DocumentoPdf documento)
    {
        ArgumentNullException.ThrowIfNull(documento);
        return new(null, documento.DocMdp == NivelDocMdp.SinCambios ? ErrorDeColocacion.NoAdmiteMasFirmas : null);
    }
}
