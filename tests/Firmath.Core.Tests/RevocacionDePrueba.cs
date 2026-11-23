// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Security.Cryptography.X509Certificates;

using Firmath.Core.Verificacion;

namespace Firmath.Core.Tests;

/// <summary>Revocación simulada sin red: responde lo que diga la prueba y anota cuántas veces y con qué permiso se le preguntó.</summary>
internal sealed class RevocacionDePrueba : IRevocationChecker
{
    public EstadoDeRevocacion Estado { get; set; } = EstadoDeRevocacion.NoComprobado;

    public int Consultas { get; private set; }

    public bool? Permitida { get; private set; }

    public EstadoDeRevocacion Consultar(X509Certificate2 certificado, IReadOnlyList<X509Certificate2> cadena, DateTimeOffset aFecha, bool permitida)
    {
        Consultas++;
        Permitida = permitida;
        return permitida ? Estado : EstadoDeRevocacion.NoComprobado;
    }
}
