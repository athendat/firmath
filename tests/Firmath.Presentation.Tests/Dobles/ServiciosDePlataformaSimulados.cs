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
