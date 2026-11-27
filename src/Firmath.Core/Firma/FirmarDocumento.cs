// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Pdf;
using Firmath.Core.Verificacion;

namespace Firmath.Core.Firma;

/// <summary>Qué impidió firmar, sin textos de interfaz.</summary>
public enum ErrorDeFirma
{
    CertificadoSinUsoDeFirma,
    CertificadoVencido,
    CertificadoAunNoVigente,

    /// <summary>El documento tiene una certificación DocMDP P=1.</summary>
    NoAdmiteMasFirmas,

    PdfIlegible,
    PdfDanado,
    PdfProtegido,
    ContrasenaPdfIncorrecta,

    /// <summary>Una firma visible cuyo área se superpone con la de otra firma del documento.</summary>
    EncimaDeOtraFirma,

    /// <summary>El firmado escrito no pasó la comprobación posterior; no se guardó.</summary>
    ComprobacionFallida,

    SinPermisoParaGuardar,

    /// <summary>No queda espacio en el disco para guardar el firmado.</summary>
    SinEspacio,
}

/// <summary>
/// Lo que pide quien firma. <see cref="RutaDestino"/> es el nombre propuesto: si ya existe se añade «(n)».
/// Sin <see cref="Colocacion"/> la firma es invisible.
/// </summary>
public sealed record SolicitudDeFirma(string RutaOriginal, string RutaDestino, CertificadoAbierto Certificado)
{
    public string? ContrasenaPdf { get; init; }

    public Colocacion? Colocacion { get; init; }

    public byte[]? AparienciaPng { get; init; }

    /// <summary>El ajuste «Añadir sello de tiempo».</summary>
    public bool AnadirSelloDeTiempo { get; init; }

    /// <summary>El ajuste «Dirección del servicio de sellado» (vacía por defecto: sin sello).</summary>
    public string? DireccionDelSello { get; init; }

    /// <summary>El ajuste «Comprobar certificados en línea»: si está activado, se mira antes de firmar si el certificado está revocado.</summary>
    public bool ComprobarEnLinea { get; init; }

    /// <summary>El ajuste «Recordar dónde coloco la firma»: con firma visible y activado, se guarda la colocación.</summary>
    public bool RecordarColocacion { get; init; }
}

/// <summary>Con <see cref="Error"/> null, <see cref="RutaDelFirmado"/> es la ruta donde quedó el firmado.</summary>
public sealed record ResultadoDeFirma(string? RutaDelFirmado, AlgoritmoHash Hash, ErrorDeFirma? Error)
{
    /// <summary>Con <see cref="EstadoDelSello.Fallido"/> se firmó sin sello y hay que avisar.</summary>
    public EstadoDelSello Sello { get; init; }
}

/// <summary>
/// Caso de uso FirmarDocumento: comprueba el certificado, elige el hash según la clave, firma en un temporal junto
/// al destino (con sello de tiempo si está activado y hay dirección), comprueba el resultado y solo entonces lo
/// renombra. El original nunca cambia.
/// </summary>
public sealed class FirmarDocumento(
    IPdfEngine motor, IFirmanteCms firmanteCms, ISignatureVerifier verificador, ITimestampClient tsa, IClock reloj,
    IColocacionRecordadaStore recordadas, IRevocationChecker revocacion)
{
    public ResultadoDeFirma Ejecutar(SolicitudDeFirma solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        var certificado = solicitud.Certificado;
        var hash = ReglasDeCertificado.HashSegunClave(certificado.Certificado);

        if (ReglasDeCertificado.ComprobarParaFirmar(certificado.Certificado, reloj.Ahora) is { } errorCert)
            return new(null, hash, errorCert switch
            {
                ErrorDeCertificado.SinUsoDeFirma => ErrorDeFirma.CertificadoSinUsoDeFirma,
                ErrorDeCertificado.AunNoVigente => ErrorDeFirma.CertificadoAunNoVigente,
                _ => ErrorDeFirma.CertificadoVencido,
            });

        if (solicitud.ComprobarEnLinea && EstaRevocado(certificado))
            return new(null, hash, ErrorDeFirma.CertificadoVencido);

        var (selloPedido, direccion) = DireccionDelSello(solicitud);
        var carpeta = Path.GetDirectoryName(Path.GetFullPath(solicitud.RutaDestino))!;
        var temporal = Path.Combine(carpeta, $".firmath-{Guid.NewGuid():N}.tmp");
        try
        {
            var antes = motor.Abrir(solicitud.RutaOriginal, solicitud.ContrasenaPdf);
            if (!PdfReparado.SePuedeFirmar(antes, solicitud.RutaOriginal)) return new(null, hash, ErrorDeFirma.PdfDanado);
            if (antes.DocMdp == NivelDocMdp.SinCambios) return new(null, hash, ErrorDeFirma.NoAdmiteMasFirmas);
            if (solicitud.Colocacion is { } colocacion && ColocarFirma.EstaEncimaDeOtraFirma(antes, colocacion))
                return new(null, hash, ErrorDeFirma.EncimaDeOtraFirma);

            var firma = motor.Firmar(new PeticionDeFirmaPdf(
                solicitud.RutaOriginal, temporal, hash, datos => firmanteCms.Firmar(datos, certificado, hash))
            {
                ContrasenaPdf = solicitud.ContrasenaPdf,
                Colocacion = solicitud.Colocacion,
                AparienciaPng = solicitud.Colocacion is null ? null : solicitud.AparienciaPng,
                CertificadoFirmante = certificado.Certificado.RawData,
                HoraDeclarada = reloj.Ahora,
                SellarTiempo = direccion is null ? null : (huella, h) => tsa.Sellar(direccion, huella, h),
                ReescribirSiEstaReparado = antes.Reparado,
            });

            if (!EsCorrecto(solicitud, temporal, firma.NombreDelCampo, incremental: !antes.Reparado))
                return new(null, hash, ErrorDeFirma.ComprobacionFallida);

            var estadoDelSello = !selloPedido ? EstadoDelSello.NoPedido : firma.ConSello ? EstadoDelSello.Anadido : EstadoDelSello.Fallido;
            var rutaDelFirmado = RenombrarSinSobrescribir(temporal, solicitud.RutaDestino);
            if (solicitud.RecordarColocacion) RecordarColocacion(solicitud.Colocacion, antes);
            return new(rutaDelFirmado, hash, null) { Sello = estadoDelSello };
        }
        catch (PdfEngineException ex)
        {
            return new(null, hash, ex.Fallo switch
            {
                FalloPdf.Danado => ErrorDeFirma.PdfDanado,
                FalloPdf.Protegido => ErrorDeFirma.PdfProtegido,
                FalloPdf.ContrasenaIncorrecta => ErrorDeFirma.ContrasenaPdfIncorrecta,
                FalloPdf.FirmaNoCabe => ErrorDeFirma.ComprobacionFallida,
                _ => ErrorDeFirma.PdfIlegible,
            });
        }
        catch (UnauthorizedAccessException)
        {
            return new(null, hash, ErrorDeFirma.SinPermisoParaGuardar);
        }
        catch (IOException ex)
        {
            return new(null, hash, ClasificarErrorDeEscritura(ex));
        }
        finally
        {
            if (File.Exists(temporal)) File.Delete(temporal);
        }
    }

    /// <summary>
    /// Pregunta a <see cref="IRevocationChecker"/> (OCSP o CRL; se ejecuta fuera del hilo de interfaz, como todo el caso
    /// de uso) si el certificado del firmante está revocado hoy. Sin red o sin respuesta no bloquea: FIRMATH es primero sin conexión.
    /// </summary>
    private bool EstaRevocado(CertificadoAbierto certificado)
    {
        using var cadena = new System.Security.Cryptography.X509Certificates.X509Chain();
        var p = cadena.ChainPolicy;
        p.RevocationMode = System.Security.Cryptography.X509Certificates.X509RevocationMode.NoCheck;
        p.DisableCertificateDownloads = true;
        p.VerificationFlags = System.Security.Cryptography.X509Certificates.X509VerificationFlags.AllFlags;
        foreach (var i in certificado.Intermedios) p.ExtraStore.Add(i);
        cadena.Build(certificado.Certificado);
        var elementos = cadena.ChainElements.Select(el => el.Certificate).ToList();
        return revocacion.Consultar(certificado.Certificado, elementos, reloj.Ahora, permitida: true) == EstadoDeRevocacion.Revocado;
    }

    /// <summary>
    /// Guarda la colocación con el tamaño de su página. Si el almacén no puede escribir, el firmado ya está hecho: solo
    /// se pierde el recuerdo, así que no se informa como error.
    /// </summary>
    private void RecordarColocacion(Colocacion? colocacion, DocumentoPdf documento)
    {
        if (colocacion is null) return;
        var pagina = documento.Paginas.FirstOrDefault(p => p.Numero == colocacion.Pagina);
        if (pagina is null) return;
        var geometria = GeometriaPagina.De(pagina);
        var (ancho, alto) = geometria.Tamano;
        try
        {
            recordadas.Guardar(new ColocacionRecordada(colocacion, documento.Paginas.Count, ancho, alto, geometria.Giro));
        }
        catch (IOException)
        {
            // El firmado ya está guardado: solo no se recuerda la colocación.
        }
        catch (UnauthorizedAccessException)
        {
            // Igual que con IOException: el firmado ya está guardado.
        }
    }

    /// <summary>
    /// El sello solo se pide si está activado y hay dirección; sin ellos no se intenta ninguna conexión. Una dirección
    /// que no es HTTP(S) absoluta tampoco se conecta, pero cuenta como un sello pedido que falló.
    /// </summary>
    private static (bool Pedido, Uri? Direccion) DireccionDelSello(SolicitudDeFirma solicitud)
    {
        if (!solicitud.AnadirSelloDeTiempo || string.IsNullOrWhiteSpace(solicitud.DireccionDelSello)) return (false, null);
        bool esHttp = Uri.TryCreate(solicitud.DireccionDelSello.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        return (true, esHttp ? uri : null);
    }

    /// <summary>
    /// Distingue el disco lleno (Windows: ERROR_DISK_FULL / ERROR_HANDLE_DISK_FULL; Android: ENOSPC) del resto de
    /// fallos de escritura.
    /// </summary>
    internal static ErrorDeFirma ClasificarErrorDeEscritura(IOException ex)
    {
        const int ErrorDiskFull = unchecked((int)0x80070070);
        const int ErrorHandleDiskFull = unchecked((int)0x80070027);
        if (ex.HResult is ErrorDiskFull or ErrorHandleDiskFull || ex.Message.Contains("No space left on device", StringComparison.Ordinal))
            return ErrorDeFirma.SinEspacio;
        return ErrorDeFirma.SinPermisoParaGuardar;
    }

    /// <summary>Mueve el temporal al destino; si ya existe, prueba «nombre (2).pdf», «nombre (3).pdf»…</summary>
    private static string RenombrarSinSobrescribir(string temporal, string destino)
    {
        var carpeta = Path.GetDirectoryName(Path.GetFullPath(destino))!;
        var nombre = Path.GetFileName(destino);
        for (int n = 1; ; n++)
        {
            var candidato = Path.Combine(carpeta, NombresDeFirmado.Candidato(nombre, n));
            if (File.Exists(candidato)) continue;
            try
            {
                File.Move(temporal, candidato, overwrite: false);
                return candidato;
            }
            catch (IOException) when (File.Exists(candidato))
            {
                // Otro proceso lo creó entre la comprobación y el renombrado: se prueba el siguiente.
            }
        }
    }

    /// <summary>
    /// El firmado empieza con los bytes del original (revisión incremental; no se exige si el original estaba reparado
    /// y sin firmas, porque el motor lo reescribe completo), el motor puede volver a abrirlo sin repararlo y contiene el
    /// campo recién firmado, que cubre todo el archivo y cuyo CMS es íntegro según <see cref="ISignatureVerifier"/>.
    /// </summary>
    private bool EsCorrecto(SolicitudDeFirma solicitud, string temporal, string campo, bool incremental)
    {
        var firmado = File.ReadAllBytes(temporal);
        if (incremental)
        {
            var original = File.ReadAllBytes(solicitud.RutaOriginal);
            if (firmado.Length <= original.Length || !firmado.AsSpan(0, original.Length).SequenceEqual(original)) return false;
        }
        try
        {
            var despues = motor.Abrir(temporal, solicitud.ContrasenaPdf);
            if (despues.Reparado || !despues.CamposDeFirma.Any(c => c.Nombre == campo && c.Firmado)) return false;
            var firma = motor.LeerFirma(temporal, campo, solicitud.ContrasenaPdf);
            return firma.FinFirmado == firmado.Length
                && firma.BytesFirmados(firmado) is { } bytesFirmados
                && verificador.Comprobar(bytesFirmados, firma.Cms).Integra;
        }
        catch (PdfEngineException)
        {
            return false;
        }
    }
}
