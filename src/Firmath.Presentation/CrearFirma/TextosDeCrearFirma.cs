// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.CrearFirma;

/// <summary>
/// Los textos de Crear mi firma que cambian según la plataforma: el ratón o el dedo, arrastrar un archivo o
/// fotografiar el papel. Cada plataforma registra los suyos.
/// </summary>
public interface ITextosDeCrearFirma
{
    string LienzoAccesible { get; }

    string LienzoVacio { get; }

    string LienzoAyuda { get; }

    /// <summary>El título de la zona de la pestaña Imagen.</summary>
    string ImagenZona { get; }

    /// <summary>La línea bajo el título de la zona de la pestaña Imagen.</summary>
    string ImagenFormatos { get; }
}

/// <summary>Los textos de Windows.</summary>
public sealed class TextosDeCrearFirmaDeEscritorio : ITextosDeCrearFirma
{
    public string LienzoAccesible => Textos.CrearFirma_LienzoAccesible;

    public string LienzoVacio => Textos.CrearFirma_LienzoVacio;

    public string LienzoAyuda => Textos.CrearFirma_LienzoAyuda;

    public string ImagenZona => Textos.CrearFirma_ImagenZona;

    public string ImagenFormatos => Textos.CrearFirma_ImagenFormatos;
}

/// <summary>Los textos de Android, del diseño móvil.</summary>
public sealed class TextosDeCrearFirmaMovil : ITextosDeCrearFirma
{
    public string LienzoAccesible => Textos.MovilFirma_LienzoAccesible;

    public string LienzoVacio => Textos.MovilFirma_LienzoVacio;

    public string LienzoAyuda => Textos.MovilFirma_LienzoAyuda;

    public string ImagenZona => Textos.MovilFirma_ImagenZona;

    public string ImagenFormatos => Textos.MovilFirma_ImagenFormatos;
}
