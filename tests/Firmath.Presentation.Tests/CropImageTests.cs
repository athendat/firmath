// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;
using Firmath.Presentation.Tests.Dobles;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Presentation.Tests;

/// <summary>
/// S3 de la pantalla Recortar (#105, Android): la foto o la imagen de la galería pasa por Recortar antes de llegar a
/// Crear mi firma, que la espera sin perder lo que ya tenía.
/// </summary>
public sealed class CropImageTests : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

    private readonly CropperDouble _cropper = new();
    private readonly PhotoCamera _camera = new();
    private readonly Escenario _e;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "firmath-crop-" + Guid.NewGuid().ToString("N"));

    public CropImageTests()
    {
        Directory.CreateDirectory(_folder);
        _cropper.Folder = _folder;
        _e = new Escenario(primeraVez: true, plataforma: s => s
            .AddSingleton<ICamera>(_camera)
            .AddSingleton<IImageCropper>(_cropper)
            .AddTransient<CropImageViewModel>());
    }

    public void Dispose()
    {
        _e.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private string Image(string name)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, Png);
        return path;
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
    public async Task The_photo_opens_in_Recortar_upright_with_the_initial_area()
    {
        _camera.Photo = Image("foto.jpg");
        var vm = await ReachAsync();

        var taking = vm.TakePhotoCommand.ExecuteAsync(null);

        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);
        Assert.Equal(_cropper.Prepared(_camera.Photo), crop.ImagePath);
        Assert.Equal(CropArea.Initial, crop.Area);
        Assert.Equal("Recorta tu firma", crop.Title);
        Assert.False(taking.IsCompleted);
    }

    [Fact]
    public async Task Using_the_crop_brings_the_cropped_image_back_to_Crear_mi_firma_without_losing_what_it_had()
    {
        _camera.Photo = Image("foto.jpg");
        var vm = await ReachAsync();
        vm.OpcionLugar = true;
        vm.Lugar = "La Habana";

        var taking = vm.TakePhotoCommand.ExecuteAsync(null);
        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);
        crop.DragCorner(CropCorner.BottomRight, -0.2, -0.3);
        await crop.UseCropCommand.ExecuteAsync(null);
        await taking;

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.Equal(new CropArea(0.1, 0.1, 0.7, 0.6), _cropper.LastArea);
        Assert.Equal(Path.GetFileName(_cropper.LastCropped), vm.NombreDeLaImagen);
        Assert.Equal("La Habana", vm.Lugar);
        Assert.True(vm.GuardarCommand.CanExecute(null));
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task Cancelling_Recortar_goes_back_without_an_image()
    {
        _camera.Photo = Image("foto.jpg");
        var vm = await ReachAsync();

        var taking = vm.TakePhotoCommand.ExecuteAsync(null);
        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);
        await crop.CancelCommand.ExecuteAsync(null);
        await taking;

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.Null(vm.NombreDeLaImagen);
        Assert.Null(vm.Error);
    }

    [Fact]
    public async Task The_system_Back_button_in_Recortar_cancels_the_crop()
    {
        _camera.Photo = Image("foto.jpg");
        var vm = await ReachAsync();

        var taking = vm.TakePhotoCommand.ExecuteAsync(null);
        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);
        Assert.False(((IAtrasConsumible)crop).AlPulsarAtras());
        await _e.Navegacion.VolverAsync();
        await taking;

        Assert.Same(vm, _e.Navegacion.Visible);
        Assert.Null(vm.NombreDeLaImagen);
    }

    [Fact]
    public async Task The_gallery_image_also_goes_through_Recortar()
    {
        _e.Imagenes.Imagen = Image("galeria.png");
        var vm = await ReachAsync();

        var choosing = vm.ElegirImagenCommand.ExecuteAsync(null);
        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);
        await crop.UseCropCommand.ExecuteAsync(null);
        await choosing;

        Assert.Equal(Path.GetFileName(_cropper.LastCropped), vm.NombreDeLaImagen);
    }

    [Fact]
    public async Task A_recovered_photo_goes_through_Recortar_and_then_opens_Crear_mi_firma()
    {
        var photo = Image("foto.jpg");
        await _e.Navegacion.IniciarAsync();
        await _e.ElegirCertificadoAsync();

        var opening = _e.Crear<RecoveredPhotoOpener>().OpenAsync(photo);
        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);
        await crop.UseCropCommand.ExecuteAsync(null);
        await opening;

        var vm = Assert.IsType<CrearFirmaViewModel>(_e.Navegacion.Visible);
        Assert.True(vm.EsImagen);
        Assert.Equal(Path.GetFileName(_cropper.LastCropped), vm.NombreDeLaImagen);
    }

    [Fact]
    public async Task If_the_image_cannot_be_prepared_Recortar_says_so_and_lets_you_go_back()
    {
        _camera.Photo = Image("foto.jpg");
        _cropper.FailToPrepare = true;
        var vm = await ReachAsync();

        var taking = vm.TakePhotoCommand.ExecuteAsync(null);
        var crop = Assert.IsType<CropImageViewModel>(_e.Navegacion.Visible);

        Assert.Equal("No pudimos abrir esta imagen. Prueba con otra foto.", crop.Error);
        Assert.False(crop.UseCropCommand.CanExecute(null));
        await crop.CancelCommand.ExecuteAsync(null);
        await taking;
        Assert.Null(vm.NombreDeLaImagen);
    }

    private sealed class PhotoCamera : ICamera
    {
        public string? Photo { get; set; }

        public Task<string?> TakePhotoAsync() => Task.FromResult(Photo);
    }

    private sealed class CropperDouble : IImageCropper
    {
        public string Folder { get; set; } = string.Empty;

        public bool FailToPrepare { get; set; }

        public CropArea? LastArea { get; private set; }

        public string? LastCropped { get; private set; }

        public string Prepared(string path) => Path.Combine(Folder, "derecha_" + Path.GetFileName(path));

        public Task<string> PrepareAsync(string path)
        {
            if (FailToPrepare)
            {
                return Task.FromException<string>(new IOException("imagen ilegible"));
            }

            var prepared = Prepared(path);
            File.Copy(path, prepared, overwrite: true);
            return Task.FromResult(prepared);
        }

        public Task<string> CropAsync(string path, CropArea area)
        {
            LastArea = area;
            LastCropped = Path.Combine(Folder, "recorte_" + Guid.NewGuid().ToString("N")[..6] + ".png");
            File.Copy(path, LastCropped);
            return Task.FromResult(LastCropped);
        }
    }
}
