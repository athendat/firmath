// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Windows.Input;
using Firmath.App.Maui.Temas;
using Firmath.Presentation.Confirmar;

namespace Firmath.App.Maui.Controles;

/// <summary>
/// La franja de error de las pantallas de Android: borde, icono según la gravedad (✕ en lacre para un error, ⚠ en
/// ámbar para un aviso), palabra, frase y botón de salida. Todo es opcional salvo la gravedad; lo que una pantalla
/// añade dentro va como contenido (<see cref="Extra"/>), entre la frase y la salida.
/// </summary>
[ContentProperty(nameof(Extra))]
public sealed partial class FranjaDeError : Border
{
    public static readonly BindableProperty GravedadProperty = Propiedad<GravedadDeError>(nameof(Gravedad), GravedadDeError.Error);
    public static readonly BindableProperty PalabraProperty = Propiedad<string?>(nameof(Palabra), null);
    public static readonly BindableProperty FraseProperty = Propiedad<string?>(nameof(Frase), null);
    public static readonly BindableProperty SalidaTextoProperty = Propiedad<string?>(nameof(SalidaTexto), null);
    public static readonly BindableProperty SalidaComandoProperty = Propiedad<ICommand?>(nameof(SalidaComando), null);
    public static readonly BindableProperty PalabraEnColorProperty = Propiedad<bool>(nameof(PalabraEnColor), true);
    public static readonly BindableProperty EspaciadoProperty = Propiedad<double>(nameof(Espaciado), 10);
    public static readonly BindableProperty EspaciadoDelTextoProperty = Propiedad<double>(nameof(EspaciadoDelTexto), 4);

    public FranjaDeError()
    {
        InitializeComponent();
        Actualizar();
    }

    public GravedadDeError Gravedad { get => (GravedadDeError)GetValue(GravedadProperty); set => SetValue(GravedadProperty, value); }

    /// <summary>El título: lo que lee TalkBack para saber la gravedad.</summary>
    public string? Palabra { get => (string?)GetValue(PalabraProperty); set => SetValue(PalabraProperty, value); }

    public string? Frase { get => (string?)GetValue(FraseProperty); set => SetValue(FraseProperty, value); }

    public string? SalidaTexto { get => (string?)GetValue(SalidaTextoProperty); set => SetValue(SalidaTextoProperty, value); }

    public ICommand? SalidaComando { get => (ICommand?)GetValue(SalidaComandoProperty); set => SetValue(SalidaComandoProperty, value); }

    /// <summary>Si la palabra va en lacre (grafito en un aviso); si no, en el color normal del texto.</summary>
    public bool PalabraEnColor { get => (bool)GetValue(PalabraEnColorProperty); set => SetValue(PalabraEnColorProperty, value); }

    /// <summary>Separación entre el texto, el contenido extra y la salida.</summary>
    public double Espaciado { get => (double)GetValue(EspaciadoProperty); set => SetValue(EspaciadoProperty, value); }

    /// <summary>Separación entre la palabra y la frase.</summary>
    public double EspaciadoDelTexto { get => (double)GetValue(EspaciadoDelTextoProperty); set => SetValue(EspaciadoDelTextoProperty, value); }

    /// <summary>El contenido que la pantalla añade dentro de la franja.</summary>
    public View? Extra
    {
        get => Contenido.Content;
        set
        {
            Contenido.Content = value;
            Contenido.RemoveBinding(IsVisibleProperty);
            if (value is null)
            {
                Contenido.IsVisible = false;
            }
            else
            {
                // Si el contenido se oculta, el hueco también: no deja separación de más.
                Contenido.SetBinding(IsVisibleProperty, new Binding(nameof(IsVisible), source: value));
            }
        }
    }

    private static BindableProperty Propiedad<T>(string nombre, T? porDefecto) =>
        BindableProperty.Create(nombre, typeof(T), typeof(FranjaDeError), porDefecto,
            propertyChanged: (franja, _, _) => ((FranjaDeError)franja).Actualizar());

    private void Actualizar()
    {
        var esAviso = Gravedad == GravedadDeError.Aviso;
        Tokens.Enlazar(this, StrokeProperty, esAviso ? "ambar" : "lacre");
        IconoDeError.IsVisible = !esAviso;
        IconoDeAviso.IsVisible = esAviso;

        EtiquetaPalabra.Text = Palabra;
        EtiquetaPalabra.IsVisible = !string.IsNullOrEmpty(Palabra);
        // Lacre solo para la palabra de un error que la pide en color; si no, el color normal del texto (grafito).
        var enLacre = PalabraEnColor && !esAviso;
        Tokens.Enlazar(EtiquetaPalabra, Label.TextColorProperty, enLacre ? "lacre" : "grafito");

        EtiquetaFrase.Text = Frase;
        EtiquetaFrase.IsVisible = !string.IsNullOrEmpty(Frase);
        Texto.IsVisible = EtiquetaPalabra.IsVisible || EtiquetaFrase.IsVisible;
        Texto.Spacing = EspaciadoDelTexto;

        BotonSalida.Text = SalidaTexto;
        BotonSalida.Command = SalidaComando;
        BotonSalida.IsVisible = !string.IsNullOrEmpty(SalidaTexto);
        Pila.Spacing = Espaciado;
    }
}
