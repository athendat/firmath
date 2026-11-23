// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Core.Firma;

/// <summary>Cómo se nombra un firmado cuando ya existe otro con el mismo nombre: «nombre (2).pdf», «nombre (3).pdf»…</summary>
public static class NombresDeFirmado
{
    /// <summary>
    /// El primer nombre libre: <paramref name="nombre"/> si <paramref name="existe"/> dice que no está, y si no
    /// «nombre (2).ext», «nombre (3).ext»… La plataforma no decide el nombre: el primer duplicado es siempre «(2)».
    /// </summary>
    public static string SinRepetir(string nombre, Func<string, bool> existe)
    {
        ArgumentNullException.ThrowIfNull(nombre);
        ArgumentNullException.ThrowIfNull(existe);
        for (var n = 1; ; n++)
        {
            var candidato = Candidato(nombre, n);
            if (!existe(candidato))
            {
                return candidato;
            }
        }
    }

    /// <summary>El nombre del intento <paramref name="n"/>: el original para 1 y «nombre (n).ext» para los demás.</summary>
    internal static string Candidato(string nombre, int n) =>
        n == 1 ? nombre : $"{Path.GetFileNameWithoutExtension(nombre)} ({n}){Path.GetExtension(nombre)}";
}
