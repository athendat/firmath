// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Movil;
using Firmath.Presentation.Navegacion;

using Microsoft.Maui.Controls.Shapes;

using Trazado = Microsoft.Maui.Controls.Shapes.Path;

namespace Firmath.App.Maui.Vistas;

/// <summary>
/// La barra inferior con las cuatro secciones (ADR 0005). Es un control propio, no las pestañas del Shell: lee del
/// servicio de navegación de Presentation si se ve (<see cref="INavigationService.NavegacionPrincipalVisible"/>) y
/// qué sección está a la vista (<see cref="INavigationService.DestinoActual"/>), y al tocar un elemento navega con
/// <see cref="INavigationService.IrADestinoAsync"/>. Cada página de sección la lleva al pie; se actualiza al cargarse
/// y cada vez que su página vuelve a aparecer. Por debajo de <see cref="AnchoDelRiel"/> dp de ancho es una barra en la
/// última fila del Grid de su página; a partir de ahí es un riel vertical de 88 dp en una columna a la izquierda,
/// con el mismo marcado. La colocación la hace el propio control sobre el Grid que lo contiene, así que las páginas
/// no cambian. Mientras el teclado del sistema está abierto no se ve.
/// </summary>
// CA1001: la escucha del teclado (objeto Java) se libera en AlDescargar, no al desechar el control.
#pragma warning disable CA1001
public sealed class BarraDeSecciones : ContentView
{
    internal const double AnchoDelRiel = 600;
    private const double AnchoDeLaColumnaDelRiel = 88;
    private const string Circulo = "M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 Z";

    // Los iconos son los del lienzo (24×24): el contorno de cada uno y, para la sección elegida, su versión rellena.
    private static readonly Elemento[] Elementos =
    [
        new(
            DestinoPrincipal.Firmar,
            () => TextosDeLaBarra.De(DestinoPrincipal.Firmar),
            Relleno: ["M6,3 H14 L18,7 V21 H6 Z"],
            RellenoConTrazo: 1.5,
            Detalle: ["M9,16 C10.5,14 11.5,14 12,16 C12.5,18 13.5,18 15,15"],
            DetalleConTrazo: 1.5),
        new(
            DestinoPrincipal.Verificar,
            () => TextosDeLaBarra.De(DestinoPrincipal.Verificar),
            Relleno: [Circulo],
            RellenoConTrazo: 1.5,
            Detalle: ["M8,12.5 L11,15.5 L16,9.5"],
            DetalleConTrazo: 1.8),
        new(
            DestinoPrincipal.MisCertificados,
            () => TextosMovil.BarraCertificados,
            Relleno: ["M5,5 H19 A2,2 0 0 1 21,7 V17 A2,2 0 0 1 19,19 H5 A2,2 0 0 1 3,17 V7 A2,2 0 0 1 5,5 Z"],
            RellenoConTrazo: 1.5,
            Detalle: ["M6.5,12 A2.5,2.5 0 1 0 11.5,12 A2.5,2.5 0 1 0 6.5,12 Z", "M14,10 H18 M14,14 H17"],
            DetalleConTrazo: 1.5),
        new(
            DestinoPrincipal.Ajustes,
            () => TextosDeLaBarra.De(DestinoPrincipal.Ajustes),
            Relleno: ["M16,4.4 A2.6,2.6 0 1 0 16,9.6 A2.6,2.6 0 1 0 16,4.4 Z", "M10,14.4 A2.6,2.6 0 1 0 10,19.6 A2.6,2.6 0 1 0 10,14.4 Z"],
            RellenoConTrazo: 0,
            Detalle: ["M4,7 H14 M18,7 H20 M4,17 H8 M12,17 H20"],
            DetalleConTrazo: 2,
            DetalleEsRelleno: true),
    ];

    private readonly Grid _elementos = new();
    private readonly Grid _contenido = new();
    private readonly BoxView _linea = new();
    private readonly List<Vista> _vistas = [];
    private Page? _pagina;
    private Grid? _rejilla;
    private bool _riel;
    private bool _tecladoAbierto;
    private bool _navegacionVisible = true;
    private ColumnDefinitionCollection? _columnasOriginales;
    private readonly Dictionary<View, int> _columnasDeLosHijos = [];
#if ANDROID
    private Android.Views.View? _raiz;
    private EscuchaDelTeclado? _escuchaDelTeclado;
#endif

    public BarraDeSecciones()
    {
        _contenido.SetDynamicResource(BackgroundColorProperty, "papel-hoja");
        _linea.SetDynamicResource(BoxView.ColorProperty, "pliegue");
        _contenido.Add(_linea);
        _contenido.Add(_elementos);
        Content = _contenido;

        for (var i = 0; i < Elementos.Length; i++)
        {
            var vista = Crear(Elementos[i]);
            _vistas.Add(vista);
            _elementos.Add(vista.Celda);
        }

        Disponer(riel: false);

        Loaded += (_, _) => AlCargar();
        Unloaded += (_, _) => AlDescargar();
        HandlerChanged += (_, _) => AnunciarComoNavegacion();
        Actualizar();
    }

    private void AlCargar()
    {
        _rejilla = Parent as Grid;
        if (_rejilla is not null)
        {
            _rejilla.SizeChanged += AlCambiarElTamano;
            AjustarAlAncho();
        }

        EscucharAlTeclado();
        _pagina = BuscarPagina();
        if (_pagina is not null)
        {
            _pagina.Appearing += AlAparecerLaPagina;
        }

        Actualizar();
    }

    private void AlDescargar()
    {
        if (_rejilla is not null)
        {
            _rejilla.SizeChanged -= AlCambiarElTamano;
            _rejilla = null;
        }

        DejarDeEscucharAlTeclado();
        if (_pagina is not null)
        {
            _pagina.Appearing -= AlAparecerLaPagina;
            _pagina = null;
        }
    }

    private void AlCambiarElTamano(object? remitente, EventArgs e) => AjustarAlAncho();

    private void AjustarAlAncho()
    {
        if (_rejilla is null || _rejilla.Width <= 0)
        {
            return;
        }

        var riel = _rejilla.Width >= AnchoDelRiel;
        if (riel != _riel)
        {
            Disponer(riel);
        }
    }

    // Barra: una fila de cuatro columnas en la última fila del Grid de la página. Riel: cuatro filas en una columna de
    // 88 dp a la izquierda; el resto de lo que lleva el Grid pasa a la columna siguiente.
    private void Disponer(bool riel)
    {
        _riel = riel;
        _elementos.RowDefinitions.Clear();
        _elementos.ColumnDefinitions.Clear();
        _contenido.RowDefinitions.Clear();
        _contenido.ColumnDefinitions.Clear();
        for (var i = 0; i < _vistas.Count; i++)
        {
            if (riel)
            {
                _elementos.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetRow(_vistas[i].Celda, i);
                Grid.SetColumn(_vistas[i].Celda, 0);
            }
            else
            {
                _elementos.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                Grid.SetRow(_vistas[i].Celda, 0);
                Grid.SetColumn(_vistas[i].Celda, i);
            }
        }

        if (riel)
        {
            HeightRequest = -1;
            WidthRequest = AnchoDeLaColumnaDelRiel;
            _elementos.RowSpacing = 16;
            _elementos.Padding = new Thickness(0, 24, 0, 0);
            _elementos.VerticalOptions = LayoutOptions.Start;
            _contenido.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _contenido.ColumnDefinitions.Add(new ColumnDefinition(1));
            _linea.WidthRequest = 1;
            _linea.HeightRequest = -1;
            Grid.SetRow(_linea, 0);
            Grid.SetColumn(_linea, 1);
            Grid.SetRow(_elementos, 0);
            Grid.SetColumn(_elementos, 0);
        }
        else
        {
            WidthRequest = -1;
            HeightRequest = 80;
            _elementos.RowSpacing = 0;
            _elementos.Padding = new Thickness(0);
            _elementos.VerticalOptions = LayoutOptions.Fill;
            _contenido.RowDefinitions.Add(new RowDefinition(1));
            _contenido.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            _linea.WidthRequest = -1;
            _linea.HeightRequest = 1;
            Grid.SetRow(_linea, 0);
            Grid.SetColumn(_linea, 0);
            Grid.SetRow(_elementos, 1);
            Grid.SetColumn(_elementos, 0);
        }

        ColocarEnLaRejilla();
    }

    private void ColocarEnLaRejilla()
    {
        var rejilla = _rejilla;
        if (rejilla is null)
        {
            return;
        }

        if (_riel)
        {
            if (_columnasOriginales is null)
            {
                _columnasOriginales = rejilla.ColumnDefinitions;
                foreach (var hijo in rejilla.Children.OfType<View>().Where(h => !ReferenceEquals(h, this)))
                {
                    _columnasDeLosHijos[hijo] = Grid.GetColumn(hijo);
                }
            }

            rejilla.ColumnDefinitions =
            [
                new ColumnDefinition(IsVisible ? AnchoDeLaColumnaDelRiel : 0),
                new ColumnDefinition(GridLength.Star),
            ];
            foreach (var hijo in _columnasDeLosHijos.Keys)
            {
                Grid.SetColumn(hijo, 1);
            }

            Grid.SetRow(this, 0);
            Grid.SetColumn(this, 0);
            Grid.SetRowSpan(this, Math.Max(1, rejilla.RowDefinitions.Count));
        }
        else
        {
            if (_columnasOriginales is not null)
            {
                rejilla.ColumnDefinitions = _columnasOriginales;
                foreach (var (hijo, columna) in _columnasDeLosHijos)
                {
                    Grid.SetColumn(hijo, columna);
                }

                _columnasOriginales = null;
                _columnasDeLosHijos.Clear();
            }

            Grid.SetRow(this, Math.Max(0, rejilla.RowDefinitions.Count - 1));
            Grid.SetColumn(this, 0);
            Grid.SetRowSpan(this, 1);
        }
    }

    protected override void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == IsVisibleProperty.PropertyName && _riel && _rejilla is { ColumnDefinitions.Count: 2 } rejilla)
        {
            rejilla.ColumnDefinitions[0].Width = IsVisible ? AnchoDeLaColumnaDelRiel : 0;
        }
    }

    private void AlAparecerLaPagina(object? remitente, EventArgs e) => Actualizar();

    private Page? BuscarPagina()
    {
        Element? elemento = this;
        while (elemento is not null and not Page)
        {
            elemento = elemento.Parent;
        }

        return elemento as Page;
    }

    private static INavigationService? Navegacion =>
        IPlatformApplication.Current?.Services.GetService<INavigationService>();

    /// <summary>Lee la navegación: si la barra se ve y qué sección marca.</summary>
    public void Actualizar()
    {
        var navegacion = Navegacion;
        if (navegacion is null)
        {
            _navegacionVisible = false;
            IsVisible = false;
            return;
        }

        _navegacionVisible = navegacion.NavegacionPrincipalVisible;
        IsVisible = _navegacionVisible && !_tecladoAbierto;
        var actual = navegacion.DestinoActual;
        for (var i = 0; i < Elementos.Length; i++)
        {
            _vistas[i].Marcar(actual == Elementos[i].Destino, Elementos[i].Nombre());
        }
    }

    // Teclado: con el del sistema abierto la barra o el riel se oculta. Se detecta con los insets de la ventana
    // (WindowInsetsCompat.Type.Ime) cada vez que cambia el diseño de la ventana, que es cuando el teclado entra o sale.
    private void EscucharAlTeclado()
    {
#if ANDROID
        if (_escuchaDelTeclado is not null || Handler?.PlatformView is not Android.Views.View vista)
        {
            return;
        }

        _raiz = vista.RootView;
        if (_raiz is null)
        {
            return;
        }

        _escuchaDelTeclado = new EscuchaDelTeclado(ComprobarElTeclado);
        _raiz.ViewTreeObserver?.AddOnGlobalLayoutListener(_escuchaDelTeclado);
        ComprobarElTeclado();
#endif
    }

    private void DejarDeEscucharAlTeclado()
    {
#if ANDROID
        if (_escuchaDelTeclado is not null && _raiz?.ViewTreeObserver is { IsAlive: true } observador)
        {
            observador.RemoveOnGlobalLayoutListener(_escuchaDelTeclado);
        }

        _escuchaDelTeclado?.Dispose();
        _escuchaDelTeclado = null;
        _raiz = null;
#endif
    }

#if ANDROID
    private void ComprobarElTeclado()
    {
        if (_raiz is null)
        {
            return;
        }

        var insets = AndroidX.Core.View.ViewCompat.GetRootWindowInsets(_raiz);
        var abierto = insets?.IsVisible(AndroidX.Core.View.WindowInsetsCompat.Type.Ime()) ?? false;
        if (abierto != _tecladoAbierto)
        {
            _tecladoAbierto = abierto;
            IsVisible = _navegacionVisible && !_tecladoAbierto;
        }
    }

    private sealed class EscuchaDelTeclado(Action alCambiar) : Java.Lang.Object, Android.Views.ViewTreeObserver.IOnGlobalLayoutListener
    {
        public void OnGlobalLayout() => alCambiar();
    }
#endif

    // TalkBack: la barra es una región de navegación entre secciones. El título del panel la anuncia al entrar.
    private void AnunciarComoNavegacion()
    {
#if ANDROID
        if (Handler?.PlatformView is Android.Views.View vista)
        {
            AndroidX.Core.View.ViewCompat.SetAccessibilityPaneTitle(vista, TextosDeLaBarra.Secciones);
        }
#endif
    }

    private static Vista Crear(Elemento elemento)
    {
        var contorno = new Grid { WidthRequest = 24, HeightRequest = 24 };
        var relleno = new Grid { WidthRequest = 24, HeightRequest = 24, IsVisible = false };
        foreach (var datos in elemento.Contorno())
        {
            contorno.Add(Trazo(datos, "grafito", 1.5, null));
        }

        foreach (var datos in elemento.Relleno)
        {
            relleno.Add(Trazo(datos, "icono-relleno", elemento.RellenoConTrazo, "icono-relleno"));
        }

        foreach (var datos in elemento.Detalle)
        {
            relleno.Add(elemento.DetalleEsRelleno
                ? Trazo(datos, "icono-relleno", elemento.DetalleConTrazo, null)
                : Trazo(datos, "icono-detalle", elemento.DetalleConTrazo, null));
        }

        var iconos = new Grid { WidthRequest = 24, HeightRequest = 24, Children = { contorno, relleno } };
        var pildora = new Border
        {
            WidthRequest = 56,
            HeightRequest = 32,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            HorizontalOptions = LayoutOptions.Center,
            Content = iconos,
        };

        var texto = new Label { FontSize = 12, HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
        texto.SetDynamicResource(Label.TextColorProperty, "grafito");

        var celda = new Grid { MinimumHeightRequest = 48 };
        celda.Add(new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center, Children = { pildora, texto } });
        var toque = new TapGestureRecognizer();
        toque.Tapped += async (_, _) =>
        {
            var navegacion = Navegacion;
            if (navegacion is not null)
            {
                await navegacion.IrADestinoAsync(elemento.Destino);
            }
        };
        celda.GestureRecognizers.Add(toque);
        return new Vista(celda, pildora, contorno, relleno, texto);
    }

    // Los iconos, tal cual el lienzo: trazos de 1,5 dp con extremos y uniones redondeados.
    private static Trazado Trazo(string datos, string colorDeTrazo, double grosor, string? colorDeRelleno)
    {
        var trazo = new Trazado
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(datos)!,
            StrokeThickness = grosor,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Aspect = Stretch.None,
        };
        trazo.SetDynamicResource(Shape.StrokeProperty, colorDeTrazo);
        if (colorDeRelleno is not null)
        {
            trazo.SetDynamicResource(Shape.FillProperty, colorDeRelleno);
        }

        return trazo;
    }

    private sealed record Elemento(
        DestinoPrincipal Destino,
        Func<string> Nombre,
        string[] Relleno,
        double RellenoConTrazo,
        string[] Detalle,
        double DetalleConTrazo,
        bool DetalleEsRelleno = false)
    {
        // El contorno es la misma geometría que la versión rellena: figura base y detalles.
        public IEnumerable<string> Contorno() => DetalleEsRelleno
            ? ["M4,7 H14 M18,7 H20 M4,17 H8 M12,17 H20", "M14,7 A2,2 0 1 0 18,7 A2,2 0 1 0 14,7 Z", "M8,17 A2,2 0 1 0 12,17 A2,2 0 1 0 8,17 Z"]
            : [.. Relleno, .. Detalle];
    }

    private sealed record Vista(Grid Celda, Border Pildora, Grid Contorno, Grid Relleno, Label Texto)
    {
        public void Marcar(bool elegido, string nombre)
        {
            Contorno.IsVisible = !elegido;
            Relleno.IsVisible = elegido;
            if (elegido)
            {
                Pildora.SetDynamicResource(VisualElement.BackgroundColorProperty, "tinta-lavada");
                Texto.SetDynamicResource(Label.TextColorProperty, "tinta");
            }
            else
            {
                Pildora.RemoveDynamicResource(VisualElement.BackgroundColorProperty);
                Pildora.ClearValue(VisualElement.BackgroundColorProperty);
                Texto.SetDynamicResource(Label.TextColorProperty, "grafito");
            }

            Texto.FontAttributes = elegido ? FontAttributes.Bold : FontAttributes.None;
            Texto.Text = nombre;
            SemanticProperties.SetDescription(Celda, elegido ? TextosMovil.BarraElegido(nombre) : nombre);
        }
    }
}
