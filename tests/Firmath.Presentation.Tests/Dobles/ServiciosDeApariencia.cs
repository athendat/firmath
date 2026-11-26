// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core;
using Firmath.Core.Firma;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Tests.Dobles;

internal sealed class SelectorDeImagenesSimulado : ISelectorDeImagenes
{
    public string? Imagen { get; set; }

    public Task<string?> ElegirImagenAsync() => Task.FromResult(Imagen);
}

/// <summary>Un generador de PNG falso: devuelve bytes reconocibles y recuerda qué se le pidió.</summary>
internal sealed class RenderizadorSimulado : IAppearanceRenderer
{
    public List<SolicitudDeApariencia> Solicitudes { get; } = [];

    public bool Falla { get; set; }

    /// <summary>Si no es null, el PNG que se devuelve (por ejemplo, uno de verdad para que el motor lo dibuje).</summary>
    public byte[]? Devolver { get; set; }

    public SolicitudDeApariencia Ultima => Solicitudes[^1];

    public Task<byte[]> GenerarPngAsync(SolicitudDeApariencia solicitud)
    {
        Solicitudes.Add(solicitud);
        return Falla
            ? Task.FromException<byte[]>(new InvalidOperationException("Sin motor de dibujo"))
            : Task.FromResult(Devolver ?? new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, (byte)Solicitudes.Count });
    }
}

internal sealed class AparienciaEnMemoria : IAparienciaStore
{
    public Apariencia? Guardada { get; set; }

    public Apariencia? Cargar() => Guardada;

    public void Guardar(Apariencia apariencia) => Guardada = apariencia;
}

internal sealed class RelojSimulado : IClock
{
    public DateTimeOffset Ahora { get; set; } = DateTimeOffset.UtcNow;
}
