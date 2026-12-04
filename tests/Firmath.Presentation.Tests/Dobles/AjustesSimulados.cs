// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>Almacén de ajustes en memoria con la opción de fallar al guardar, como lo haría Windows sin permiso.</summary>
internal sealed class AlmacenDeAjustesSimulado : AlmacenDeAjustesEnMemoria
{
    /// <summary>Si true, guardar lanza el error que daría Windows al no poder escribir.</summary>
    public bool FallaAlGuardar { get; set; }

    /// <summary>Si no es null, cargar lanza este error, como si el archivo de ajustes estuviera ilegible.</summary>
    public Exception? ErrorAlCargar { get; set; }

    /// <summary>Cuántas veces se ha intentado guardar, con éxito o no.</summary>
    public int Intentos { get; private set; }

    public override AjustesDeUsuario Cargar(string carpetaPorDefecto)
    {
        if (ErrorAlCargar is { } error)
        {
            throw error;
        }

        return base.Cargar(carpetaPorDefecto);
    }

    public override void Guardar(AjustesDeUsuario ajustes)
    {
        Intentos++;
        if (FallaAlGuardar)
        {
            throw new UnauthorizedAccessException("Sin permiso para escribir ajustes.");
        }

        base.Guardar(ajustes);
    }
}

/// <summary>El servicio de tema simulado: anota cada tema que se le pide aplicar, en orden.</summary>
internal sealed class ServicioDeTemaSimulado : IServicioDeTema
{
    /// <summary>Los temas aplicados, en el orden en que se aplicaron.</summary>
    public List<Tema> Aplicados { get; } = [];

    public void Aplicar(Tema tema) => Aplicados.Add(tema);
}

/// <summary>Una versión fija, distinta de la del ensamblado, para comprobar que el pie la toma de la costura.</summary>
internal sealed class VersionSimulada(string version) : IVersionDelProducto
{
    public string Version => version;
}
