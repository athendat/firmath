// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;
using System.Runtime.InteropServices.WindowsRuntime;

using Firmath.App.WinUI.Servicios;
using Firmath.Presentation.CrearFirma;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;

using Windows.Foundation;
using Windows.Storage.Streams;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// Crear mi firma. Recibe su ViewModel como parámetro de navegación. InkCanvas no existe en WinUI estable:
/// el trazo se captura con eventos de puntero sobre el lienzo y se pinta con polilíneas; el ViewModel guarda
/// los puntos y la plataforma genera el PNG con Win2D. El trazo aparece en la vista previa con una animación
/// de dur-trazo, salvo que Windows pida reducir movimiento.
/// </summary>
public sealed partial class CrearFirmaPage : Page
{
    // dur-trazo (0,55 s).
    private static readonly TimeSpan DuracionDelTrazo = TimeSpan.FromMilliseconds(550);

    private Polyline? _enCurso;
    private uint? _punteroActivo;

    public CrearFirmaPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la pantalla.</summary>
    public CrearFirmaViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (CrearFirmaViewModel)e.Parameter;
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        base.OnNavigatedTo(e);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        base.OnNavigatedFrom(e);
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        // Al editar una firma guardada, sus trazos ya están en el ViewModel.
        Redibujar();
        await MostrarVistaPreviaAsync(animar: false);
    }

    private async void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(CrearFirmaViewModel.Trazos):
                Redibujar();
                break;
            case nameof(CrearFirmaViewModel.VistaPrevia):
                await MostrarVistaPreviaAsync(animar: ViewModel.EsDibujar && ViewModel.HayTrazo);
                break;
        }
    }

    // ----- Lienzo -----

    private void Lienzo_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var punto = e.GetCurrentPoint(Lienzo);
        if (_punteroActivo is not null || !EsContacto(punto))
        {
            return;
        }

        _punteroActivo = e.Pointer.PointerId;
        Lienzo.CapturePointer(e.Pointer);
        var posicion = punto.Position;
        ViewModel.IniciarTrazo(posicion.X, posicion.Y);
        _enCurso = NuevaPolilinea();
        _enCurso.Points.Add(posicion);
        Tinta.Children.Add(_enCurso);
        e.Handled = true;
    }

    private void Lienzo_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_punteroActivo != e.Pointer.PointerId || _enCurso is null)
        {
            return;
        }

        // Todos los puntos intermedios, para que el trazo salga suave aunque el movimiento sea rápido.
        foreach (var punto in e.GetIntermediatePoints(Lienzo).Reverse())
        {
            ViewModel.AgregarPunto(punto.Position.X, punto.Position.Y);
            _enCurso.Points.Add(punto.Position);
        }

        e.Handled = true;
    }

    private async void Lienzo_PointerFinalizado(object sender, PointerRoutedEventArgs e)
    {
        if (_punteroActivo != e.Pointer.PointerId)
        {
            return;
        }

        _punteroActivo = null;
        _enCurso = null;
        Lienzo.ReleasePointerCapture(e.Pointer);
        await ViewModel.TerminarTrazoAsync();
    }

    /// <summary>Ratón con el botón izquierdo, o lápiz y dedo al tocar.</summary>
    private static bool EsContacto(PointerPoint punto) =>
        punto.PointerDeviceType != PointerDeviceType.Mouse || punto.Properties.IsLeftButtonPressed;

    private Polyline NuevaPolilinea() => new()
    {
        // El pincel de tinta de la plantilla, para que cambie con el tema.
        Stroke = MuestraDeTinta.Fill,
        StrokeThickness = 2.6,
        StrokeLineJoin = PenLineJoin.Round,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        IsHitTestVisible = false,
    };

    private void Redibujar()
    {
        Tinta.Children.Clear();
        foreach (var trazo in ViewModel.Trazos)
        {
            var linea = NuevaPolilinea();
            foreach (var punto in trazo)
            {
                linea.Points.Add(new Point(punto.X, punto.Y));
            }

            Tinta.Children.Add(linea);
        }
    }

    // ----- Vista previa -----

    private async Task MostrarVistaPreviaAsync(bool animar)
    {
        if (ViewModel.VistaPrevia is not { } png)
        {
            Previa.Source = null;
            return;
        }

        using var flujo = new InMemoryRandomAccessStream();
        await flujo.WriteAsync(png.AsBuffer());
        flujo.Seek(0);
        var imagen = new BitmapImage();
        await imagen.SetSourceAsync(flujo);
        Previa.Source = imagen;

        if (animar && !App.Services.GetRequiredService<Movimiento>().Reducido)
        {
            Revelar();
        }
    }

    /// <summary>El velo se retira de izquierda a derecha en dur-trazo, como si el trazo se escribiera.</summary>
    private void Revelar()
    {
        Velo.Visibility = Visibility.Visible;
        var animacion = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = DuracionDelTrazo,
            EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(animacion, EscalaDelVelo);
        Storyboard.SetTargetProperty(animacion, "ScaleX");
        var historia = new Storyboard();
        historia.Children.Add(animacion);
        historia.Completed += (_, _) => Velo.Visibility = Visibility.Collapsed;
        historia.Begin();
    }

    // ----- Imagen -----

    private void ZonaImagen_DragOver(object sender, DragEventArgs e) => ZonaDeArrastre.Aceptar(e);

    private async void ZonaImagen_Drop(object sender, DragEventArgs e)
    {
        if (await ZonaDeArrastre.RutaSoltadaAsync(e) is { } ruta)
        {
            await ViewModel.AbrirImagenAsync(ruta);
        }
    }
}
