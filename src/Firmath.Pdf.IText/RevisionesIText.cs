using Firmath.Core.Pdf;

using iText.Kernel.Pdf;

namespace Firmath.Pdf.IText;

/// <summary>
/// iText da las revisiones (<see cref="PdfRevisionsReader"/>) y los objetos que cambia cada una, pero no las clasifica.
/// Aquí se clasifica cada revisión comparando sus objetos con los de la revisión anterior (nota del motor, §4):
/// un diccionario de firma nuevo → firma o sello de documento; el catálogo que solo cambia /DSS (y /Extensions) y lo
/// que cuelga de /DSS → DSS; /Info, /Metadata → metadatos; cualquier otra cosa → otro. Las revisiones hasta la primera
/// firma (sin incluirla) son el original.
/// </summary>
internal static class RevisionesIText
{
    private enum Cambio { Ninguno, Dss, Metadatos, Otro }

    public static List<RevisionPdf> Leer(byte[] pdf, string? contrasena)
    {
        List<DocumentRevision> revisiones;
        using (var lector = ITextPdfEngine.LectorDe(pdf, contrasena))
            revisiones = [.. new PdfRevisionsReader(lector).GetAllRevisions()];

        var fines = revisiones.Select(r => FinConSaltoDeLinea(pdf, r.GetEofOffset())).ToList();
        if (fines.Count == 0) fines.Add(pdf.Length);
        fines[^1] = pdf.Length;

        var resultado = new List<RevisionPdf>(fines.Count);
        PdfDocument? anterior = null;
        bool hayFirma = false;
        try
        {
            for (int i = 0; i < fines.Count; i++)
            {
                var actual = Abrir(pdf, fines[i], contrasena);
                var modificados = i < revisiones.Count ? revisiones[i].GetModifiedObjects() : [];
                var tipo = Clasificar(anterior, actual, modificados, hayFirma);
                hayFirma |= tipo is TipoDeRevision.Firma or TipoDeRevision.SelloDeDocumento;
                resultado.Add(new RevisionPdf(i + 1, fines[i], tipo));
                anterior?.Close();
                anterior = actual;
            }
        }
        finally
        {
            anterior?.Close();
        }
        return resultado;
    }

    private static PdfDocument Abrir(byte[] pdf, long fin, string? contrasena) =>
        new(ITextPdfEngine.LectorDe(fin >= pdf.Length ? pdf : pdf[..(int)fin], contrasena));

    /// <summary>El fin de revisión incluye el salto de línea que sigue a <c>%%EOF</c>, como en miPDFlib.</summary>
    private static long FinConSaltoDeLinea(byte[] pdf, long fin)
    {
        if (fin < pdf.Length && pdf[fin] == '\r') fin++;
        if (fin < pdf.Length && pdf[fin] == '\n') fin++;
        return fin;
    }

    private static TipoDeRevision Clasificar(PdfDocument? anterior, PdfDocument actual, ICollection<PdfIndirectReference> modificados, bool hayFirmaAntes)
    {
        var numeros = modificados.Select(r => r.GetObjNumber()).Where(n => n > 0).Distinct().ToList();
        foreach (var n in numeros)
        {
            if (actual.GetPdfObject(n) is not PdfDictionary d || d.Get(PdfName.ByteRange) is null) continue;
            if (anterior is not null && n < anterior.GetNumberOfPdfObjects() && Iguales(anterior.GetPdfObject(n), d)) continue;
            bool sello = PdfName.DocTimeStamp.Equals(d.GetAsName(PdfName.Type)) || PdfName.ETSI_RFC3161.Equals(d.GetAsName(PdfName.SubFilter));
            return sello ? TipoDeRevision.SelloDeDocumento : TipoDeRevision.Firma;
        }
        if (!hayFirmaAntes || anterior is null) return TipoDeRevision.Original;

        var catalogo = actual.GetCatalog().GetPdfObject();
        int numCatalogo = catalogo.GetIndirectReference()?.GetObjNumber() ?? -1;
        int numInfo = (actual.GetTrailer().Get(PdfName.Info, false) as PdfIndirectReference)?.GetObjNumber() ?? -1;
        int numMetadatos = (catalogo.Get(PdfName.Metadata, false) as PdfIndirectReference)?.GetObjNumber() ?? -1;
        var delDss = Alcanzables(catalogo.Get(PdfName.DSS, false));

        var cambios = new List<Cambio>();
        foreach (var n in numeros)
        {
            var nuevo = actual.GetPdfObject(n);
            var viejo = n < anterior.GetNumberOfPdfObjects() ? anterior.GetPdfObject(n) : null;
            if (nuevo is PdfStream s && (PdfName.XRef.Equals(s.GetAsName(PdfName.Type)) || PdfName.ObjStm.Equals(s.GetAsName(PdfName.Type)))) continue;
            if (Iguales(viejo, nuevo)) continue;
            if (n == numCatalogo) cambios.Add(CambioDelCatalogo(viejo as PdfDictionary, catalogo));
            else if (n == numInfo || n == numMetadatos) cambios.Add(Cambio.Metadatos);
            else if (delDss.Contains(n)) cambios.Add(Cambio.Dss);
            else cambios.Add(Cambio.Otro);
        }
        if (cambios.Contains(Cambio.Otro)) return TipoDeRevision.Otro;
        if (cambios.Contains(Cambio.Metadatos)) return TipoDeRevision.Metadatos;
        if (cambios.Contains(Cambio.Dss)) return TipoDeRevision.Dss;
        return TipoDeRevision.Otro;
    }

    private static Cambio CambioDelCatalogo(PdfDictionary? viejo, PdfDictionary nuevo)
    {
        if (viejo is null) return Cambio.Otro;
        var claves = viejo.KeySet().Union(nuevo.KeySet()).Where(k => !Iguales(viejo.Get(k, false), nuevo.Get(k, false))).ToList();
        if (claves.Count == 0) return Cambio.Ninguno;
        if (claves.TrueForAll(k => k.Equals(PdfName.DSS) || k.Equals(PdfName.Extensions))) return Cambio.Dss;
        if (claves.TrueForAll(k => k.Equals(PdfName.Metadata))) return Cambio.Metadatos;
        return Cambio.Otro;
    }

    /// <summary>Los números de los objetos indirectos que cuelgan de <paramref name="raiz"/> (p. ej. /DSS y sus /VRI, /Certs, /OCSPs, /CRLs).</summary>
    private static HashSet<int> Alcanzables(PdfObject? raiz)
    {
        var vistos = new HashSet<int>();
        var pendientes = new Stack<PdfObject>();
        if (raiz is not null) pendientes.Push(raiz);
        while (pendientes.Count > 0)
        {
            var o = pendientes.Pop();
            if (o is PdfIndirectReference r)
            {
                if (!vistos.Add(r.GetObjNumber())) continue;
                if (r.GetRefersTo() is { } destino) pendientes.Push(destino);
                continue;
            }
            if (o.GetIndirectReference() is { } propia && o is PdfDictionary or PdfArray) vistos.Add(propia.GetObjNumber());
            if (o is PdfDictionary d)
                foreach (var k in d.KeySet()) pendientes.Push(d.Get(k, false));
            else if (o is PdfArray a)
                for (int i = 0; i < a.Size(); i++) pendientes.Push(a.Get(i, false));
        }
        return vistos;
    }

    /// <summary>Igualdad estructural sin seguir las referencias indirectas (se comparan por número).</summary>
    private static bool Iguales(PdfObject? a, PdfObject? b)
    {
        if (a is null || b is null) return a is null && b is null;
        if (a is PdfIndirectReference ra && b is PdfIndirectReference rb) return ra.GetObjNumber() == rb.GetObjNumber() && ra.GetGenNumber() == rb.GetGenNumber();
        if (a.GetType() != b.GetType()) return false;
        switch (a)
        {
            case PdfStream sa:
                var sb = (PdfStream)b;
                return IgualesDiccionarios(sa, sb, ignorar: PdfName.Length) && sa.GetBytes(false).AsSpan().SequenceEqual(sb.GetBytes(false));
            case PdfDictionary da:
                return IgualesDiccionarios(da, (PdfDictionary)b, ignorar: null);
            case PdfArray aa:
                var ab = (PdfArray)b;
                if (aa.Size() != ab.Size()) return false;
                for (int i = 0; i < aa.Size(); i++)
                    if (!Iguales(aa.Get(i, false), ab.Get(i, false))) return false;
                return true;
            case PdfString ta:
                return ta.GetValueBytes().AsSpan().SequenceEqual(((PdfString)b).GetValueBytes());
            default:
                return a.Equals(b) || string.Equals(a.ToString(), b.ToString(), StringComparison.Ordinal);
        }
    }

    private static bool IgualesDiccionarios(PdfDictionary a, PdfDictionary b, PdfName? ignorar)
    {
        var claves = a.KeySet().Union(b.KeySet()).Where(k => !k.Equals(ignorar));
        return claves.All(k => Iguales(a.Get(k, false), b.Get(k, false)));
    }
}
