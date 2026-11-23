// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Bienvenida;

/// <summary>
/// Los textos de la Bienvenida que cambian según la plataforma: dónde pasa todo y dónde está el certificado
/// (el PC o el teléfono). Cada plataforma registra los suyos.
/// </summary>
public interface ITextosDeBienvenida
{
    /// <summary>"Abre un PDF, coloca tu firma y fírmalo…"</summary>
    string Cuerpo { get; }

    /// <summary>Lo que hace falta: el certificado.</summary>
    string NecesitaCertificado { get; }
}

/// <summary>Los textos de Windows.</summary>
public sealed class TextosDeBienvenidaDeEscritorio : ITextosDeBienvenida
{
    public string Cuerpo => Textos.Bienvenida_Cuerpo;

    public string NecesitaCertificado => Textos.Bienvenida_NecesitaCertificado;
}

/// <summary>Los textos de Android, del diseño móvil.</summary>
public sealed class TextosDeBienvenidaMovil : ITextosDeBienvenida
{
    public string Cuerpo => Textos.MovilFirma_BienvenidaCuerpo;

    public string NecesitaCertificado => Textos.MovilFirma_BienvenidaNecesitaCertificado;
}
