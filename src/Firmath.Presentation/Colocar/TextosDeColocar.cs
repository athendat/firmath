// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Colocar;

/// <summary>
/// Lo que de Colocar cambia según la plataforma: los textos (clic o toque, flechas o dedo, "Este PDF ya tiene" o "Ya
/// tiene") y si hay columna de miniaturas. Cada plataforma registra los suyos.
/// </summary>
public interface ITextosDeColocar
{
    /// <summary>"Paso 2 de 3", con o sin el nombre de la etapa.</summary>
    string Etapa { get; }

    string PistaInicial { get; }

    /// <summary>La pista con la firma colocada; lleva la página en {0}.</summary>
    string PistaColocada { get; }

    /// <summary>La pista con la firma ya colocada desde la colocación recordada; lleva la página en {0}.</summary>
    string PistaRecordada { get; }

    string RecuadroAccesible { get; }

    string InvisibleTexto { get; }

    string CambiarApariencia { get; }

    string AvisoAntes { get; }

    /// <summary>Con un solo firmante; lleva su nombre en {0}.</summary>
    string AvisoDe { get; }

    string AvisoFin { get; }

    string VerFirmas { get; }

    /// <summary>Si se dibuja la columna de miniaturas (el teléfono no: pasa de página con anterior y siguiente).</summary>
    bool MuestraMiniaturas { get; }
}

/// <summary>Los textos de Windows.</summary>
public sealed class TextosDeColocarDeEscritorio : ITextosDeColocar
{
    public string Etapa => Textos.Colocar_Etapa;

    public string PistaInicial => Textos.Colocar_PistaInicial;

    public string PistaColocada => Textos.Colocar_PistaColocada;

    public string PistaRecordada => Textos.Recordar_PistaColocada;

    public string RecuadroAccesible => Textos.Colocar_RecuadroAccesible;

    public string InvisibleTexto => Textos.Colocar_Invisible;

    public string CambiarApariencia => Textos.Colocar_CambiarApariencia;

    public string AvisoAntes => Textos.Colocar_AvisoAntes;

    public string AvisoDe => Textos.Colocar_AvisoDe;

    public string AvisoFin => Textos.Colocar_AvisoFin;

    public string VerFirmas => Textos.Colocar_VerFirmas;

    public bool MuestraMiniaturas => true;
}

/// <summary>Los textos de Android, del diseño móvil.</summary>
public sealed class TextosDeColocarMovil : ITextosDeColocar
{
    public string Etapa => Textos.MovilFirma_ColocarEtapa;

    public string PistaInicial => Textos.MovilFirma_PistaInicial;

    public string PistaColocada => Textos.MovilFirma_PistaColocada;

    public string PistaRecordada => Textos.Recordar_PistaColocadaMovil;

    public string RecuadroAccesible => Textos.MovilFirma_RecuadroAccesible;

    public string InvisibleTexto => Textos.MovilFirma_InvisibleTexto;

    public string CambiarApariencia => Textos.MovilFirma_CambiarApariencia;

    public string AvisoAntes => Textos.MovilFirma_AvisoAntes;

    public string AvisoDe => Textos.MovilFirma_AvisoDe;

    public string AvisoFin => Textos.MovilFirma_AvisoFin;

    public string VerFirmas => Textos.MovilFirma_VerFirmas;

    public bool MuestraMiniaturas => false;
}
