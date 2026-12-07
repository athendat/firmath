// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using Firmath.App.Maui.Temas;
using Firmath.Presentation.CrearFirma;

using Microsoft.Maui.Graphics.Platform;

using IImage = Microsoft.Maui.Graphics.IImage;

namespace Firmath.App.Maui.Vistas;

/// <summary>
/// Recortar (#105). Dibuja la imagen ajustada al espacio y, encima, el recuadro con sus cuatro esquinas; fuera del
/// recuadro la imagen se oscurece. Un toque cerca de una esquina la arrastra; dentro del recuadro, lo mueve.
/// </summary>
public partial class CropImagePage : ContentPage
{
    // Distancia (en puntos de pantalla) a la que un toque «agarra» una esquina.
    private const float CornerGrab = 36;

    private readonly CropDrawable _drawable = new();
    private CropImageViewModel? _vm;
    private CropCorner? _corner;
    private bool _moving;
    private PointF _last;

    public CropImagePage()
    {
        InitializeComponent();
        Area.Drawable = _drawable;
        Area.StartInteraction += OnStart;
        Area.DragInteraction += OnDrag;
        Area.EndInteraction += (_, _) => (_corner, _moving) = (null, false);
        Area.CancelInteraction += (_, _) => (_corner, _moving) = (null, false);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null)
        {
            _vm.PropertyChanged -= OnViewModelChanged;
        }

        _vm = BindingContext as CropImageViewModel;
        if (_vm is not null)
        {
            _vm.PropertyChanged += OnViewModelChanged;
            LoadImage();
        }
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CropImageViewModel.ImagePath))
        {
            LoadImage();
        }
        else if (e.PropertyName == nameof(CropImageViewModel.Area))
        {
            _drawable.Area = _vm!.Area;
            Area.Invalidate();
        }
    }

    private void LoadImage()
    {
        if (_vm?.ImagePath is not { } path || !File.Exists(path))
        {
            return;
        }

        using var stream = File.OpenRead(path);
        _drawable.Image = PlatformImage.FromStream(stream);
        _drawable.Area = _vm.Area;
        Area.Invalidate();
    }

    private void OnStart(object? sender, TouchEventArgs e)
    {
        if (_vm is null || e.Touches.Length == 0 || _drawable.ImageRect is not { Width: > 0 } image)
        {
            return;
        }

        var touch = e.Touches[0];
        _last = touch;
        var area = _vm.Area;
        var corners = new (CropCorner Corner, PointF Point)[]
        {
            (CropCorner.TopLeft, ToScreen(image, area.Left, area.Top)),
            (CropCorner.TopRight, ToScreen(image, area.Right, area.Top)),
            (CropCorner.BottomLeft, ToScreen(image, area.Left, area.Bottom)),
            (CropCorner.BottomRight, ToScreen(image, area.Right, area.Bottom)),
        };
        var nearest = corners.MinBy(c => c.Point.Distance(touch));
        if (nearest.Point.Distance(touch) <= CornerGrab)
        {
            _corner = nearest.Corner;
            return;
        }

        var inside = ToScreen(image, area.Left, area.Top) is var topLeft
            && ToScreen(image, area.Right, area.Bottom) is var bottomRight
            && touch.X >= topLeft.X && touch.X <= bottomRight.X && touch.Y >= topLeft.Y && touch.Y <= bottomRight.Y;
        _moving = inside;
    }

    private void OnDrag(object? sender, TouchEventArgs e)
    {
        if (_vm is null || e.Touches.Length == 0 || _drawable.ImageRect is not { Width: > 0 } image)
        {
            return;
        }

        var touch = e.Touches[0];
        var dx = (touch.X - _last.X) / image.Width;
        var dy = (touch.Y - _last.Y) / image.Height;
        _last = touch;
        if (_corner is { } corner)
        {
            _vm.DragCorner(corner, dx, dy);
        }
        else if (_moving)
        {
            _vm.Move(dx, dy);
        }
    }

    private static PointF ToScreen(RectF image, double x, double y) =>
        new((float)(image.X + (x * image.Width)), (float)(image.Y + (y * image.Height)));

    /// <summary>Dibuja la imagen ajustada, la zona fuera del recuadro oscurecida, el borde y las esquinas.</summary>
    private sealed class CropDrawable : IDrawable
    {
        public IImage? Image { get; set; }

        public CropArea Area { get; set; } = CropArea.Initial;

        /// <summary>Dónde quedó la imagen en el último dibujo, para traducir los toques.</summary>
        public RectF? ImageRect { get; private set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Image is null || Image.Width <= 0 || Image.Height <= 0)
            {
                return;
            }

            var scale = Math.Min(dirtyRect.Width / Image.Width, dirtyRect.Height / Image.Height);
            var width = Image.Width * scale;
            var height = Image.Height * scale;
            var image = new RectF(dirtyRect.X + ((dirtyRect.Width - width) / 2), dirtyRect.Y + ((dirtyRect.Height - height) / 2), width, height);
            ImageRect = image;
            canvas.DrawImage(Image, image.X, image.Y, image.Width, image.Height);

            var left = image.X + ((float)Area.Left * image.Width);
            var top = image.Y + ((float)Area.Top * image.Height);
            var right = image.X + ((float)Area.Right * image.Width);
            var bottom = image.Y + ((float)Area.Bottom * image.Height);

            // Color fijo: velo negro translúcido fuera del recuadro, sobre la foto, igual en los dos temas.
            canvas.FillColor = Colors.Black.WithAlpha(0.45f);
            canvas.FillRectangle(image.X, image.Y, image.Width, top - image.Y);
            canvas.FillRectangle(image.X, bottom, image.Width, image.Bottom - bottom);
            canvas.FillRectangle(image.X, top, left - image.X, bottom - top);
            canvas.FillRectangle(right, top, image.Right - right, bottom - top);

            // El recuadro y sus esquinas, en el color de papel para verse sobre cualquier foto.
            var paper = Tokens.ColorClaro("papel-hoja");
            canvas.StrokeColor = paper;
            canvas.StrokeSize = 2;
            canvas.DrawRectangle(left, top, right - left, bottom - top);
            canvas.FillColor = paper;
            foreach (var (x, y) in new[] { (left, top), (right, top), (left, bottom), (right, bottom) })
            {
                canvas.FillCircle(x, y, 10);
            }
        }
    }
}
