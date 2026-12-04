// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.UiAcceptance.Tools;

// Órdenes de la prueba de aceptación de la interfaz.
return args switch
{
    ["make-test-data", var carpeta] => MakeTestDataCommand.Run(carpeta, Console.Out),
    _ => Usage(),
};

static int Usage()
{
    Console.Error.WriteLine("Uso: make-test-data <carpeta>");
    return 2;
}
