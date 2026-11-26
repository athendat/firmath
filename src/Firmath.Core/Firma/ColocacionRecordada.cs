// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Pdf;

namespace Firmath.Core.Firma;

/// <summary>
/// La última colocación firmada, con lo necesario para decidir si sirve en otro PDF: el número de páginas del
/// documento, el tamaño, tal como se ve, de la página donde iba la apariencia y su giro (0, 90, 180 o 270, como /Rotate).
/// </summary>
public sealed record ColocacionRecordada(Colocacion Colocacion, int NumeroDePaginas, double AnchoPagina, double AltoPagina, int Rotacion);
