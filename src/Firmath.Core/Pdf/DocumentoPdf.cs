// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Pdf;

/// <summary>Rectángulo en el espacio de usuario del PDF: puntos, origen abajo a la izquierda, página sin rotar.</summary>
public readonly record struct CajaPdf(double Izquierda, double Abajo, double Derecha, double Arriba)
{
    public double Ancho => Derecha - Izquierda;
    public double Alto => Arriba - Abajo;
    public bool Vacia => Ancho <= 0 || Alto <= 0;

    public static CajaPdf DesdeTamano(double x, double y, double ancho, double alto) => new(x, y, x + ancho, y + alto);
}

/// <summary>Una página (1..n) con su MediaBox, su CropBox y su /Rotate (0, 90, 180 o 270).</summary>
public sealed record PaginaPdf(int Numero, CajaPdf MediaBox, CajaPdf CropBox, int Rotacion);

/// <summary>
/// Un campo de firma del PDF. <see cref="Pagina"/> es 0 y <see cref="Rectangulo"/> es null si el campo
/// no tiene apariencia en ninguna página (firma invisible).
/// </summary>
public sealed record CampoDeFirmaPdf(string Nombre, int Pagina, CajaPdf? Rectangulo, bool Firmado);

/// <summary>Permisos de una firma de certificación (/DocMDP /P).</summary>
public enum NivelDocMdp
{
    /// <summary>El documento no tiene firma de certificación.</summary>
    SinCertificacion,

    /// <summary>P=1: no se admite ningún cambio, tampoco otra firma.</summary>
    SinCambios,

    /// <summary>P=2: se admite rellenar formularios y firmar.</summary>
    RellenarFormularios,

    /// <summary>P=3: además se admiten anotaciones.</summary>
    RellenarFormulariosYAnotar,
}

/// <summary>Los hechos que el motor sabe de un PDF abierto.</summary>
public sealed record DocumentoPdf(IReadOnlyList<PaginaPdf> Paginas, IReadOnlyList<CampoDeFirmaPdf> CamposDeFirma, NivelDocMdp DocMdp)
{
    /// <summary>El PDF tiene contraseña de apertura (se abrió con la de usuario).</summary>
    public bool Cifrado { get; init; }

    /// <summary>
    /// La biblioteca tuvo que reconstruir la estructura (xref) para abrirlo. Core no lo verifica (un PDF truncado puede
    /// parecer un PDF sin firmas) y solo lo firma si no tiene ninguna firma, reescrito completo (ADR 0003).
    /// </summary>
    public bool Reparado { get; init; }

    /// <summary>Las revisiones del archivo en orden, de la primera a la última.</summary>
    public IReadOnlyList<RevisionPdf> Revisiones { get; init; } = [];
}

/// <summary>Qué cambió en una revisión del archivo, visto desde la primera firma anterior a ella.</summary>
public enum TipoDeRevision
{
    /// <summary>Anterior a cualquier firma: forma parte del documento que se firmó.</summary>
    Original,

    /// <summary>Añade una firma.</summary>
    Firma,

    /// <summary>Añade un sello de tiempo de documento (/SubFilter /ETSI.RFC3161).</summary>
    SelloDeDocumento,

    /// <summary>Añade o amplía los datos de validación (/DSS).</summary>
    Dss,

    /// <summary>Cambia los metadatos (/Info o /Metadata).</summary>
    Metadatos,

    /// <summary>Cualquier otro cambio: contenido de páginas, anotaciones, formularios, estructura…</summary>
    Otro,
}

/// <summary>Una revisión (1..n) que termina en el byte <see cref="Fin"/> (exclusivo) del archivo.</summary>
public sealed record RevisionPdf(int Numero, long Fin, TipoDeRevision Tipo);

/// <summary>
/// Lo que el motor lee de una firma: el /ByteRange [a b c d], los bytes de /Contents (el CMS, que puede traer ceros de
/// relleno al final) y el /SubFilter. No dice si la firma es buena: eso lo decide Core con <c>ISignatureVerifier</c>.
/// </summary>
public sealed record FirmaPdfLeida(IReadOnlyList<long> RangoDeBytes, byte[] Cms, string SubFilter)
{
    public const string SubFilterPades = "ETSI.CAdES.detached";
    public const string SubFilterPkcs7 = "adbe.pkcs7.detached";
    public const string SubFilterSelloDeDocumento = "ETSI.RFC3161";

    /// <summary>La hora declarada en el diccionario de la firma (/M), si la hay y se entiende.</summary>
    public DateTimeOffset? HoraDeclarada { get; init; }

    /// <summary>Byte en el que termina la parte firmada del archivo (c + d).</summary>
    public long FinFirmado => RangoDeBytes.Count == 4 ? RangoDeBytes[2] + RangoDeBytes[3] : 0;

    /// <summary>
    /// Los bytes que cubre la firma, [a, a+b) + [c, c+d), o null si el rango no tiene la forma de una firma PDF:
    /// empieza en 0, el hueco entre los dos tramos es exactamente <c>&lt;…&gt;</c> (/Contents) con solo dígitos hexadecimales y espacios, y no se sale del archivo.
    /// </summary>
    public byte[]? BytesFirmados(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        if (RangoDeBytes.Count != 4) return null;
        long a = RangoDeBytes[0], b = RangoDeBytes[1], c = RangoDeBytes[2], d = RangoDeBytes[3];
        if (a != 0 || b <= 0 || d < 0 || c <= b + 1 || c + d > pdf.Length) return null;
        if (pdf[b] != (byte)'<' || pdf[c - 1] != (byte)'>') return null;
        for (long i = b + 1; i < c - 1; i++)
            if (!EsHexadecimalOEspacio(pdf[i])) return null;
        return [.. pdf.AsSpan(0, (int)b), .. pdf.AsSpan((int)c, (int)d)];
    }

    private static bool EsHexadecimalOEspacio(byte x) =>
        x is >= (byte)'0' and <= (byte)'9' or >= (byte)'a' and <= (byte)'f' or >= (byte)'A' and <= (byte)'F'
            or (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n' or (byte)'\f' or 0;
}

/// <summary>Algoritmo de resumen de la firma; lo elige Core según la clave del certificado.</summary>
public enum AlgoritmoHash { Sha256, Sha384, Sha512 }

/// <summary>Construye el CMS desacoplado a partir de los bytes firmados (los dos tramos del ByteRange).</summary>
public delegate byte[] FirmaExterna(byte[] bytesFirmados);

/// <summary>Pide un token RFC 3161 sobre la huella de la firma (FirmarDocumento lo conecta con ITimestampClient).</summary>
public delegate byte[] SelloDeTiempoExterno(byte[] huella, AlgoritmoHash hash);

/// <summary>La página (1..n) y el rectángulo, en espacio de usuario, donde va la apariencia de una firma.</summary>
public sealed record Colocacion(int Pagina, CajaPdf Rectangulo);

/// <summary>Lo que el motor necesita para escribir una firma.</summary>
public sealed record PeticionDeFirmaPdf(string RutaOrigen, string RutaDestino, AlgoritmoHash Hash, FirmaExterna FirmarCms)
{
    public string? ContrasenaPdf { get; init; }

    /// <summary>Null para una firma invisible.</summary>
    public Colocacion? Colocacion { get; init; }

    /// <summary>PNG de la apariencia; solo se usa con <see cref="Colocacion"/>.</summary>
    public byte[]? AparienciaPng { get; init; }

    /// <summary>Certificado del firmante en DER (sin clave), para el nombre de la firma.</summary>
    public byte[]? CertificadoFirmante { get; init; }

    /// <summary>La hora que se declara en la firma (/M). Null: la que ponga el motor (la del equipo).</summary>
    public DateTimeOffset? HoraDeclarada { get; init; }

    /// <summary>Opcional: si falla, el motor firma sin sello e indica <see cref="ResultadoDeFirmaPdf.ConSello"/> = false.</summary>
    public SelloDeTiempoExterno? SellarTiempo { get; init; }

    /// <summary>
    /// Si el origen se tuvo que reparar al abrirlo, el motor escribe el documento completo y limpio (reescritura, no
    /// revisión incremental) y le añade la firma; el destino se abre sin reparar. Con un origen sano no cambia nada: la
    /// firma es incremental. Sin esta opción, un origen reparado no se firma (<see cref="FalloPdf.Danado"/>).
    /// Reescribir invalidaría las firmas que ya tuviera: Core solo lo pide para un PDF reparado sin firmas (ADR 0003).
    /// </summary>
    public bool ReescribirSiEstaReparado { get; init; }
}

/// <summary>Resultado del motor: el campo firmado y si lleva sello de tiempo.</summary>
public sealed record ResultadoDeFirmaPdf(string NombreDelCampo, bool ConSello);

/// <summary>Qué falló en el motor, sin textos de interfaz.</summary>
public enum FalloPdf
{
    /// <summary>No es un PDF o no se puede leer.</summary>
    Ilegible,

    /// <summary>El PDF está dañado (habría que repararlo para abrirlo).</summary>
    Danado,

    /// <summary>El PDF pide contraseña de apertura y no se dio.</summary>
    Protegido,

    /// <summary>La contraseña del PDF no es correcta.</summary>
    ContrasenaIncorrecta,

    /// <summary>El CMS no cabe en el espacio reservado en /Contents.</summary>
    FirmaNoCabe,
}

/// <summary>Fallo del motor PDF traducido a <see cref="FalloPdf"/>.</summary>
public sealed class PdfEngineException : Exception
{
    public PdfEngineException(FalloPdf fallo, Exception? interna = null) : base(fallo.ToString(), interna) => Fallo = fallo;

    public PdfEngineException() : this(FalloPdf.Ilegible) { }

    public PdfEngineException(string message) : base(message) { }

    public PdfEngineException(string message, Exception innerException) : base(message, innerException) { }

    public FalloPdf Fallo { get; }
}
