// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Temas;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>Almacén de ajustes en memoria con la opción de fallar al guardar, como lo haría Windows sin permiso.</summary>
internal sealed class AlmacenDeAjustesSimulado : AlmacenDeAjustesEnMemoria
{
    /// <summary>Si true, guardar lanza el error que daría Windows al no poder escribir.</summary>
    public bool FallaAlGuardar { get; set; }

    public override void Guardar(AjustesDeUsuario ajustes)
    {
        if (FallaAlGuardar)
        {
            throw new UnauthorizedAccessException("Sin permiso para escribir ajustes.");
        }

        base.Guardar(ajustes);
    }
}

/// <summary>Una versión fija, distinta de la del ensamblado, para comprobar que el pie la toma de la costura.</summary>
internal sealed class VersionSimulada(string version) : IVersionDelProducto
{
    public string Version => version;
}

/// <summary>Tema que anota qué se aplicó, sin tocar ninguna ventana.</summary>
internal sealed class TemaSimulado : IThemeService
{
    public Tema Actual { get; private set; } = Tema.ComoWindows;

    public void Aplicar(Tema tema)
    {
        Actual = tema;
    }
}
