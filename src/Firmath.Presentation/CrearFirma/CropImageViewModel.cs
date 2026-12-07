// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Servicios;

namespace Firmath.Presentation.CrearFirma;

/// <summary>Lo que recibe Recortar al abrirse: la imagen y a quién devolver el recorte.</summary>
/// <param name="Path">La foto o la imagen elegida.</param>
/// <param name="Completion">Recibe la ruta del recorte, o <see langword="null"/> si el usuario cancela.</param>
public sealed record CropImageArgs(string Path, TaskCompletionSource<string?> Completion);

/// <summary>
/// La pantalla Recortar (#105, Android): la imagen derecha con un recuadro que el usuario mueve y ajusta por las esquinas
/// para encuadrar su firma. «Usar recorte» devuelve el recorte a quien lo pidió (<see cref="ImageCropRequest"/>);
/// «Cancelar» y «Atrás» no devuelven nada.
/// </summary>
public sealed partial class CropImageViewModel(IImageCropper cropper, INavigationService navigation)
    : ObservableObject, INavegable, IAtrasConsumible
{
    private TaskCompletionSource<string?>? _completion;

    public string Title { get; } = Textos.CropImage_Title;

    public string Hint { get; } = Textos.CropImage_Hint;

    public string UseCropText { get; } = Textos.CropImage_Use;

    public string CancelText { get; } = Textos.CropImage_Cancel;

    /// <summary>La imagen derecha sobre la que se recorta.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseCropCommand))]
    private string? _imagePath;

    /// <summary>El recuadro, en fracciones de la imagen.</summary>
    [ObservableProperty]
    private CropArea _area = CropArea.Initial;

    /// <summary>El error de la pantalla (imagen ilegible o recorte fallido), con su frase.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _error;

    public bool HasError => Error is not null;

    /// <inheritdoc />
    public async Task AlLlegarAsync(object? parametro)
    {
        if (parametro is not CropImageArgs args)
        {
            return;
        }

        _completion = args.Completion;
        Area = CropArea.Initial;
        try
        {
            ImagePath = await cropper.PrepareAsync(args.Path).ConfigureAwait(true);
        }
        catch (Exception)
        {
            Error = Textos.CropImage_PrepareError;
        }
    }

    /// <summary>Mueve el recuadro (desplazamiento en fracciones de la imagen).</summary>
    public void Move(double dx, double dy) => Area = Area.Move(dx, dy);

    /// <summary>Arrastra una esquina del recuadro (desplazamiento en fracciones de la imagen).</summary>
    public void DragCorner(CropCorner corner, double dx, double dy) => Area = Area.DragCorner(corner, dx, dy);

    [RelayCommand(CanExecute = nameof(CanUseCrop))]
    private async Task UseCropAsync()
    {
        string cropped;
        try
        {
            cropped = await cropper.CropAsync(ImagePath!, Area).ConfigureAwait(true);
        }
        catch (Exception)
        {
            Error = Textos.CropImage_CropError;
            return;
        }

        Complete(cropped);
        await navigation.VolverAsync().ConfigureAwait(true);
    }

    private bool CanUseCrop() => ImagePath is not null;

    [RelayCommand]
    private async Task CancelAsync()
    {
        Complete(null);
        await navigation.VolverAsync().ConfigureAwait(true);
    }

    /// <inheritdoc />
    public bool AlPulsarAtras()
    {
        // «Atrás» sale de Recortar sin recorte; quien lo pidió deja de esperar.
        Complete(null);
        return false;
    }

    private void Complete(string? cropped)
    {
        _completion?.TrySetResult(cropped);
        _completion = null;
    }
}

/// <summary>
/// Abre Recortar con una imagen y espera el recorte (#105). Si la plataforma no recorta (Windows), devuelve la imagen tal
/// cual. Quien la usa (Crear mi firma) sigue abierto debajo y no pierde lo que tenía.
/// </summary>
public sealed class ImageCropRequest(INavigationService navigation, IImageCropper? cropper = null)
{
    /// <summary>La ruta del recorte; la de la imagen si no hay recorte en esta plataforma; o <see langword="null"/> si se cancela.</summary>
    public async Task<string?> RequestAsync(string path)
    {
        if (cropper is null)
        {
            return path;
        }

        var completion = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await navigation.NavigateTo<CropImageViewModel>(new CropImageArgs(path, completion)).ConfigureAwait(true);
        return await completion.Task.ConfigureAwait(true);
    }
}
