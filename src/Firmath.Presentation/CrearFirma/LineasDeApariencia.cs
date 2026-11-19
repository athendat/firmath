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

    public static IReadOnlyList<string> Componer(
        bool nombre, string? titular, bool fecha, DateTimeOffset ahora, bool motivo, string motivoTexto, bool lugar, string lugarTexto)
    {
        var lineas = new List<string> { Textos.CrearFirma_LineaFirmado };
        if (nombre && titular is { Length: > 0 })
        {
            lineas.Add(string.Format(CultureInfo.CurrentCulture, FormatoPor, titular));
        }

        if (fecha)
        {
            lineas.Add(ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture));
        }

        if (motivo && !string.IsNullOrWhiteSpace(motivoTexto))
        {
            lineas.Add(string.Format(CultureInfo.CurrentCulture, FormatoMotivo, motivoTexto.Trim()));
        }

        if (lugar && !string.IsNullOrWhiteSpace(lugarTexto))
        {
            lineas.Add(lugarTexto.Trim());
        }

        return lineas;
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
