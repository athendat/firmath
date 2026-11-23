// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Core.Firma;
using Firmath.Presentation.Confirmar;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 de los estados de error: cada error tiene su palabra (el título junto al icono), su gravedad
/// (error o aviso) y su salida, según el diseño «Estados de error».
/// </summary>
public sealed class EstadosDeErrorTests
{
    public static TheoryData<ErrorDeFirma, string, GravedadDeError, string> ErroresDeFirma => new()
    {
        { ErrorDeFirma.CertificadoVencido, "Certificado vencido o revocado", GravedadDeError.Error, "Elegir otro certificado" },
        { ErrorDeFirma.CertificadoSinUsoDeFirma, "No sirve para firmar", GravedadDeError.Error, "Elegir otro certificado" },
        { ErrorDeFirma.CertificadoAunNoVigente, "Certificado aún no válido", GravedadDeError.Error, "Elegir otro certificado" },
        { ErrorDeFirma.NoAdmiteMasFirmas, "No admite más firmas", GravedadDeError.Error, "Elegir otro PDF" },
        { ErrorDeFirma.PdfProtegido, "PDF protegido", GravedadDeError.Aviso, "Escribir contraseña del PDF" },
        { ErrorDeFirma.ContrasenaPdfIncorrecta, "Contraseña incorrecta", GravedadDeError.Error, "Escribir contraseña del PDF" },
        { ErrorDeFirma.PdfDanado, "PDF dañado", GravedadDeError.Error, "Elegir otro PDF" },
        { ErrorDeFirma.PdfIlegible, "PDF dañado", GravedadDeError.Error, "Elegir otro PDF" },
        { ErrorDeFirma.SinPermisoParaGuardar, "Sin permiso para guardar", GravedadDeError.Error, "Elegir carpeta" },
        { ErrorDeFirma.SinEspacio, "Sin espacio en el disco", GravedadDeError.Error, "Elegir carpeta" },
        { ErrorDeFirma.ComprobacionFallida, "No se pudo firmar", GravedadDeError.Error, "Volver a intentar" },
        { ErrorDeFirma.EncimaDeOtraFirma, "No se pudo firmar", GravedadDeError.Error, "Volver a intentar" },
    };

    public static TheoryData<ErrorDeCertificado, string, GravedadDeError, string> ErroresDeCertificado => new()
    {
        { ErrorDeCertificado.Vencido, "Certificado vencido o revocado", GravedadDeError.Error, "Elegir otro certificado" },
        { ErrorDeCertificado.SinUsoDeFirma, "No sirve para firmar", GravedadDeError.Error, "Elegir otro certificado" },
        { ErrorDeCertificado.AunNoVigente, "Certificado aún no válido", GravedadDeError.Error, "Elegir otro certificado" },
    };

    [Theory]
    [MemberData(nameof(ErroresDeFirma))]
    public void Cada_error_de_firma_tiene_su_palabra_su_gravedad_y_su_salida(
        ErrorDeFirma error, string palabra, GravedadDeError gravedad, string salida)
    {
        var descripcion = ConfirmarViewModel.Describir(error);

        Assert.Equal(palabra, descripcion.Palabra);
        Assert.Equal(gravedad, descripcion.Gravedad);
        Assert.Equal(salida, ConfirmarViewModel.TextoDeSalida(descripcion.Salida));
    }

    [Theory]
    [MemberData(nameof(ErroresDeCertificado))]
    public void Cada_error_del_certificado_usa_la_misma_tabla(
        ErrorDeCertificado error, string palabra, GravedadDeError gravedad, string salida)
    {
        var descripcion = ConfirmarViewModel.Describir(error);

        Assert.Equal(palabra, descripcion.Palabra);
        Assert.Equal(gravedad, descripcion.Gravedad);
        Assert.Equal(salida, ConfirmarViewModel.TextoDeSalida(descripcion.Salida));
    }
    public static TheoryData<ErrorDeFirma, string> FrasesDeLaHoja => new()
    {
        { ErrorDeFirma.CertificadoVencido, "Este certificado ya no sirve para firmar. Elige otro o renuévalo con tu autoridad de certificación." },
        { ErrorDeFirma.PdfProtegido, "Este PDF tiene contraseña de apertura. Escríbela para poder firmarlo." },
        { ErrorDeFirma.PdfDanado, "No pudimos leer este archivo. Pide una copia nueva a quien te lo envió." },
        { ErrorDeFirma.SinPermisoParaGuardar, "No podemos guardar en esa carpeta. Elige otra y tu documento firmado irá allí." },
    };

    [Theory]
    [MemberData(nameof(FrasesDeLaHoja))]
    public void Cada_estado_de_la_hoja_tiene_su_frase(ErrorDeFirma error, string frase) =>
        Assert.Equal(frase, ConfirmarViewModel.Describir(error).Frase);

    [Fact]
    public void Solo_PDF_protegido_es_un_aviso_entre_los_errores_de_firma()
    {
        var avisos = Enum.GetValues<ErrorDeFirma>()
            .Where(e => ConfirmarViewModel.Describir(e).Gravedad == GravedadDeError.Aviso);

        Assert.Equal([ErrorDeFirma.PdfProtegido], avisos);
    }
}
