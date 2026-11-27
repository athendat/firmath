// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Movil;

/// <summary>
/// Textos fijos que solo tienen las pantallas de Android (diseño móvil). Las vistas MAUI los usan con
/// <c>x:Static</c>; los textos que dependen del estado los siguen dando los ViewModels compartidos.
/// </summary>
public static class TextosMovil
{
    /// <summary>Botón principal de la Mesa.</summary>
    public static string AbrirPdf => Textos.Movil_AbrirPdf;

    /// <summary>"También desde cualquier app: ", antes de <see cref="CompartirDestino"/> en negrita.</summary>
    public static string CompartirPista => Textos.Movil_CompartirPista;

    /// <summary>"Compartir → FIRMATH", en negrita.</summary>
    public static string CompartirDestino => Textos.Movil_CompartirDestino;

    /// <summary>Botón de Importar que abre Archivos.</summary>
    public static string ElegirMiCertificado => Textos.Movil_ElegirMiCertificado;

    public static string ElegirCertificadoAyuda => Textos.Movil_ElegirCertificadoAyuda;

    /// <summary>Texto antes de <see cref="CompartirDestino"/> en la pista de Importar.</summary>
    public static string CertificadoPorCompartirAntes => Textos.Movil_CertificadoPorCompartirAntes;

    /// <summary>Texto después de <see cref="CompartirDestino"/> en la pista de Importar.</summary>
    public static string CertificadoPorCompartirDespues => Textos.Movil_CertificadoPorCompartirDespues;

    /// <summary>La etapa bajo el nombre del documento en la cabecera de Confirmar.</summary>
    public static string EtapaConfirmar => Textos.Movil_EtapaConfirmar;

    public static string Cancelar => Textos.Movil_Cancelar;

    /// <summary>Crear mi firma, pestaña Imagen: la opción de la cámara.</summary>
    public static string Fotografiar => Textos.MovilFirma_Fotografiar;

    /// <summary>Crear mi firma, pestaña Imagen: la opción de la galería.</summary>
    public static string ElegirDeLaGaleria => Textos.MovilFirma_ElegirDeLaGaleria;

    /// <summary>Botón principal de Firmado.</summary>
    public static string Compartir => Textos.Movil_Compartir;

    /// <summary>Ajustes, al pie: la palabra FIRMATH, en la fuente de la marca.</summary>
    public static string VersionMarca => Textos.MovilVerificar_VersionMarca;

    /// <summary>Ajustes, al pie: lo que sigue a FIRMATH (empieza con un espacio).</summary>
    public static string VersionResto => Textos.MovilVerificar_VersionResto;

    /// <summary>La barra inferior: el elemento de Mis certificados se llama así, más corto que el título de la pantalla.</summary>
    public static string BarraCertificados => Textos.Movil_BarraCertificados;

    /// <summary>La barra inferior: el nombre accesible del elemento elegido, con el de la sección en <paramref name="nombre"/>.</summary>
    public static string BarraElegido(string nombre) => Formato.Aplicar(Textos.Movil_BarraElegido, nombre);
}
