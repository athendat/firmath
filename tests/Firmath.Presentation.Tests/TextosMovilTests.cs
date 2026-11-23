// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Movil;

namespace Firmath.Presentation.Tests;

/// <summary>S3: los textos que solo tienen las pantallas de Android, exactamente como en el diseño móvil.</summary>
public sealed class TextosMovilTests
{
    [Fact]
    public void La_Mesa_movil_invita_a_abrir_un_PDF_o_a_compartirlo()
    {
        Assert.Equal("Abrir PDF", TextosMovil.AbrirPdf);
        Assert.Equal("También desde cualquier app: ", TextosMovil.CompartirPista);
        Assert.Equal("Compartir → FIRMATH", TextosMovil.CompartirDestino);
    }

    [Fact]
    public void Importar_en_el_telefono_explica_Archivos_y_Compartir()
    {
        Assert.Equal("Elegir mi certificado", TextosMovil.ElegirMiCertificado);
        Assert.Equal("Se abre Archivos. Búscalo en Descargas o donde lo guardaste · .p12 o .pfx", TextosMovil.ElegirCertificadoAyuda);
        Assert.Equal("¿Lo tienes en el correo o en WhatsApp? Ábrelo allí y elige ", TextosMovil.CertificadoPorCompartirAntes);
        Assert.Equal(".", TextosMovil.CertificadoPorCompartirDespues);
    }

    [Fact]
    public void Confirmar_y_Firmado_en_el_telefono_usan_las_etiquetas_del_diseno()
    {
        Assert.Equal("Paso 3 de 3 · Firmar", TextosMovil.EtapaConfirmar);
        Assert.Equal("Cancelar", TextosMovil.Cancelar);
        Assert.Equal("Compartir", TextosMovil.Compartir);
    }

    [Fact]
    public void Crear_mi_firma_ofrece_la_camara_y_la_galeria()
    {
        Assert.Equal("Fotografiar mi firma", TextosMovil.Fotografiar);
        Assert.Equal("Elegir de la galería", TextosMovil.ElegirDeLaGaleria);
    }

    [Fact]
    public void Ajustes_cierra_con_la_marca_y_la_version()
    {
        Assert.Equal("FIRMATH", TextosMovil.VersionMarca);
        Assert.Equal(" 1.0 de ATHENDAT · firmath.cu", TextosMovil.VersionResto);
    }
}
