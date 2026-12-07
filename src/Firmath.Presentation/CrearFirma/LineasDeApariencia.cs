// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Globalization;
using System.Text;

using Firmath.Core.Firma;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.CrearFirma;

/// <summary>
/// Las líneas de datos que acompañan a la apariencia ("Firmado digitalmente", "por …", fecha y hora, motivo, lugar).
/// Las usan la vista previa de Crear mi firma y Confirmar, que vuelve a dibujar el PNG al firmar para que la hora
/// sea la de la firma.
/// </summary>
internal static class LineasDeApariencia
{
    private static readonly CompositeFormat FormatoPor = CompositeFormat.Parse(Textos.CrearFirma_LineaPor);
    private static readonly CompositeFormat FormatoMotivo = CompositeFormat.Parse(Textos.CrearFirma_LineaMotivo);

    /// <summary>
    /// Las líneas de la firma. Sin ningún dato que añadir (ninguna opción marcada, o marcada sin su dato) la lista va
    /// vacía: no hay «Firmado digitalmente» ni recuadro.
    /// </summary>
    public static IReadOnlyList<string> Componer(
        bool nombre, string? titular, bool fecha, DateTimeOffset ahora, bool motivo, string motivoTexto, bool lugar, string lugarTexto)
    {
        var datos = new List<string>();
        if (nombre && titular is { Length: > 0 })
        {
            datos.Add(string.Format(CultureInfo.CurrentCulture, FormatoPor, titular));
        }

        if (fecha)
        {
            // El reloj de la app da la hora en UTC (#100): en la firma se ve la hora del equipo.
            datos.Add(ahora.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
        }

        if (motivo && !string.IsNullOrWhiteSpace(motivoTexto))
        {
            datos.Add(string.Format(CultureInfo.CurrentCulture, FormatoMotivo, motivoTexto.Trim()));
        }

        if (lugar && !string.IsNullOrWhiteSpace(lugarTexto))
        {
            datos.Add(lugarTexto.Trim());
        }

        if (datos.Count == 0)
        {
            return [];
        }

        datos.Insert(0, Textos.CrearFirma_LineaFirmado);
        return datos;
    }

    /// <summary>Lo que hay que pedir a <see cref="IAppearanceRenderer"/> para dibujar una apariencia guardada ahora.</summary>
    public static SolicitudDeApariencia Solicitud(Apariencia apariencia, string? titular, DateTimeOffset ahora)
    {
        var o = apariencia.Opciones;
        return new SolicitudDeApariencia(
            apariencia.Tipo,
            apariencia.Trazos,
            apariencia.AnchoDelLienzo,
            apariencia.AltoDelLienzo,
            apariencia.Texto,
            apariencia.Estilo,
            apariencia.Imagen,
            o.Logo ? apariencia.Logo : null,
            Componer(o.Nombre, titular, o.FechaYHora, ahora, o.Motivo, o.MotivoTexto, o.Lugar, o.LugarTexto));
    }
}
