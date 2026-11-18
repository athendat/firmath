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
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822", Justification = "Caso de uso que se inyecta; la colocación recordada le añadirá dependencias.")]
public sealed class ColocarFirma
{
    /// <summary>Firma visible en <paramref name="pagina"/> (1..n), con el área tal como se ve la página.</summary>
    public ResultadoDeColocacion Ejecutar(DocumentoPdf documento, int pagina, AreaEnPagina area)
    {
        ArgumentNullException.ThrowIfNull(documento);
        if (documento.DocMdp == NivelDocMdp.SinCambios) return new(null, ErrorDeColocacion.NoAdmiteMasFirmas);
        var datos = documento.Paginas.FirstOrDefault(p => p.Numero == pagina);
        if (datos is null) return new(null, ErrorDeColocacion.PaginaInexistente);
        if (area.Vacia) return new(null, ErrorDeColocacion.AreaVacia);

        var geometria = GeometriaPagina.De(datos);
        bool encima = documento.CamposDeFirma.Any(c =>
            c.Pagina == pagina && c.Rectangulo is { } r && geometria.AVista(r).SeSuperpone(area));
        if (encima) return new(null, ErrorDeColocacion.EncimaDeOtraFirma);

        return new(new Colocacion(pagina, geometria.AUsuario(area)), null);
    }

    /// <summary>Firma invisible: solo se comprueba que el documento admita más firmas.</summary>
    public ResultadoDeColocacion Invisible(DocumentoPdf documento)
    {
        ArgumentNullException.ThrowIfNull(documento);
        return new(null, documento.DocMdp == NivelDocMdp.SinCambios ? ErrorDeColocacion.NoAdmiteMasFirmas : null);
    }
}
