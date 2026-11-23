// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.Tests.Dobles;

internal sealed class FilePickerSimulado : IFilePicker
{
    public string? Pdf { get; set; }

    public string? Certificado { get; set; }

    public string? Carpeta { get; set; }

    public Task<string?> ElegirPdfAsync() => Task.FromResult(Pdf);

    public Task<string?> ElegirCertificadoAsync() => Task.FromResult(Certificado);

    public Task<string?> ElegirCarpetaAsync() => Task.FromResult(Carpeta);
}

internal sealed class DispatcherSimulado : IDispatcher
{
    public bool EnHiloUi => true;

    public int Invocaciones { get; private set; }

    public Task InvokeAsync(Action accion)
    {
        Invocaciones++;
        accion();
        return Task.CompletedTask;
    }
}

internal sealed class LanzadorSimulado : ILanzadorDeArchivos
{
    public List<string> Abiertos { get; } = [];

    public List<string> MostradosEnCarpeta { get; } = [];

    public Task AbrirAsync(string ruta)
    {
        Abiertos.Add(ruta);
        return Task.CompletedTask;
    }

    public Task MostrarEnCarpetaAsync(string ruta)
    {
        MostradosEnCarpeta.Add(ruta);
        return Task.CompletedTask;
    }
}

internal sealed class RutasSimuladas(string carpetaDeFirmados) : IRutasDeUsuario
{
    public string CarpetaDeFirmados { get; } = carpetaDeFirmados;
}

/// <summary>El guardado de Android simulado: se queda el firmado en memoria y devuelve una URI de MediaStore.</summary>
internal sealed class GuardadoEnTelefonoSimulado : IGuardadoDeFirmados
{
    public const string Uri = "content://media/external/file/7";

    public List<(string Nombre, byte[] Bytes)> Recibidos { get; } = [];

    /// <summary>El nombre que le da el teléfono (MediaStore puede cambiarlo si ya existía).</summary>
    public string? NombreFinal { get; set; }

    public Core.Firma.ErrorDeFirma? Error { get; set; }

    public bool EnElTelefono => true;

    public Task<FirmadoGuardado> GuardarAsync(string rutaDelFirmado)
    {
        var nombre = Path.GetFileName(rutaDelFirmado);
        var bytes = File.ReadAllBytes(rutaDelFirmado);
        File.Delete(rutaDelFirmado);
        if (Error is { } error)
        {
            return Task.FromResult(FirmadoGuardado.ConError(error));
        }

        Recibidos.Add((nombre, bytes));
        return Task.FromResult(new FirmadoGuardado(Uri, NombreFinal ?? nombre, null));
    }
}

internal sealed class CompartirSimulado : IShareService
{
    public List<string> Compartidos { get; } = [];

    public Task CompartirAsync(string ruta)
    {
        Compartidos.Add(ruta);
        return Task.CompletedTask;
    }
}

/// <summary>
/// El resolutor de Android simulado: cada URI <c>content://</c> apunta a un archivo local de la prueba, o a nada. Una ruta
/// normal se resuelve como en escritorio.
/// </summary>
internal sealed class ResolutorDeUriSimulado : IResolutorDeDocumentos
{
    public Dictionary<string, string> Archivos { get; } = [];

    public List<string> Consultadas { get; } = [];

    public Task<string?> ObtenerRutaLocalAsync(string ruta)
    {
        Consultadas.Add(ruta);
        var local = Archivos.TryGetValue(ruta, out var copia) ? copia : ruta;
        return Task.FromResult<string?>(File.Exists(local) ? local : null);
    }
}

internal sealed class AbridorDeEnlacesSimulado : IAbridorDeEnlaces
{
    public List<Uri> Abiertos { get; } = [];

    public Task AbrirAsync(Uri direccion)
    {
        Abiertos.Add(direccion);
        return Task.CompletedTask;
    }
}
