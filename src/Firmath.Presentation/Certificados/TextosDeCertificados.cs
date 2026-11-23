// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Certificados;

/// <summary>
/// Los textos de Mis certificados y de la casilla «Recordar» que cambian según dónde se guardan los
/// certificados: la cuenta de Windows o el almacén seguro del teléfono. Cada plataforma registra los suyos.
/// </summary>
public interface ITextosDeCertificados
{
    /// <summary>Mis certificados: dónde se guardan.</summary>
    string Indicacion { get; }

    /// <summary>Mis certificados: el botón para añadir otro.</summary>
    string Anadir { get; }

    /// <summary>La casilla de Importar.</summary>
    string Recordar { get; }

    /// <summary>Lo que explica la casilla de Importar.</summary>
    string RecordarAyuda { get; }

    /// <summary>Cuando no se pudo guardar el certificado al pulsar Continuar.</summary>
    string ErrorAlGuardar { get; }
}

/// <summary>Los textos de Windows: certificados cifrados con la cuenta del usuario.</summary>
public sealed class TextosDeCertificadosDeEscritorio : ITextosDeCertificados
{
    public string Indicacion => Textos.Certificados_Indicacion;

    public string Anadir => Textos.Certificados_Anadir;

    public string Recordar => Textos.Certificados_Recordar;

    public string RecordarAyuda => Textos.Certificados_RecordarAyuda;

    public string ErrorAlGuardar => Textos.Certificados_ErrorAlGuardar;
}

/// <summary>
/// Los textos de Android (diseño móvil): certificados en el almacén seguro del teléfono. El error al
/// guardar no está en el diseño: es el de escritorio con «teléfono» en lugar de «equipo».
/// </summary>
public sealed class TextosDeCertificadosMovil : ITextosDeCertificados
{
    public string Indicacion => Textos.MovilCertificados_Indicacion;

    public string Anadir => Textos.MovilCertificados_Anadir;

    public string Recordar => Textos.MovilCertificados_Recordar;

    public string RecordarAyuda => Textos.MovilCertificados_RecordarAyuda;

    public string ErrorAlGuardar => Textos.MovilCertificados_ErrorAlGuardar;
}
