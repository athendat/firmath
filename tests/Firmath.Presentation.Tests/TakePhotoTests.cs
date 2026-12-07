// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 de «Fotografiar mi firma» (Android, #104): la foto de la cámara pasa a ser la imagen de la firma, y si la cámara
/// falla el error se ve en Crear mi firma en lugar de cerrar la app.
/// </summary>
public sealed class TakePhotoTests : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

    private readonly CameraDouble _camera = new();
    private readonly Escenario _e;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "firmath-take-photo-" + Guid.NewGuid().ToString("N"));

    public TakePhotoTests()
    {
        _e = new Escenario(primeraVez: true, plataforma: s => s.AddSingleton<ICamera>(_camera));
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        _e.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private async Task<CrearFirmaViewModel> ReachAsync()
    {
        await _e.Navegacion.IniciarAsync();
        await _e.Navegacion.NavigateTo<Importar.ImportarCertificadoViewModel>();
        var importar = (Importar.ImportarCertificadoViewModel)_e.Navegacion.Visible!;
        await importar.AbrirArchivoAsync(_e.Certificado());
        importar.Contrasena = Pruebas.Comun.CertificadosDePrueba.Contrasena;
        await importar.AbrirCertificadoCommand.ExecuteAsync(null);
        await importar.ContinuarCommand.ExecuteAsync(null);
        var vm = Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
        vm.EsImagen = true;
        return vm;
    }

    [Fact]
    public async Task A_camera_failure_is_shown_on_the_screen_instead_of_closing_the_app()
    {
        _camera.Failure = new InvalidOperationException("You need to declare using the permission: android.permission.CAMERA");
        var vm = await ReachAsync();

        await vm.TakePhotoCommand.ExecuteAsync(null);

        Assert.Equal("No pudimos usar la cámara. Prueba otra vez o elige una foto de la galería.", vm.Error);
        Assert.Null(vm.NombreDeLaImagen);
        Assert.False(vm.GuardarCommand.CanExecute(null));
    }

    [Fact]
    public async Task The_photo_taken_becomes_the_signature_image()
    {
        var photo = Path.Combine(_folder, "foto.png");
        await File.WriteAllBytesAsync(photo, Png);
        _camera.Photo = photo;
        var vm = await ReachAsync();

        await vm.TakePhotoCommand.ExecuteAsync(null);

        Assert.Null(vm.Error);
        Assert.Equal("foto.png", vm.NombreDeLaImagen);
        Assert.True(vm.GuardarCommand.CanExecute(null));
        Assert.Equal(TipoDeApariencia.Imagen, _e.Renderizador.Ultima.Tipo);
        Assert.Equal(Png, _e.Renderizador.Ultima.Imagen);
    }

    [Fact]
    public async Task Cancelling_the_camera_leaves_the_screen_as_it_was()
    {
        var vm = await ReachAsync();

        await vm.TakePhotoCommand.ExecuteAsync(null);

        Assert.Null(vm.Error);
        Assert.Null(vm.NombreDeLaImagen);
    }

    private sealed class CameraDouble : ICamera
    {
        public string? Photo { get; set; }

        public Exception? Failure { get; set; }

        public Task<string?> TakePhotoAsync() =>
            Failure is { } failure ? Task.FromException<string?>(failure) : Task.FromResult(Photo);
    }
}
