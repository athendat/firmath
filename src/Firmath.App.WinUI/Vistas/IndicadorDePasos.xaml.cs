// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.WinUI.Servicios;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// La franja de pasos del flujo de firma. <see cref="PasoActual"/> (2 en Colocar, 3 en Confirmar) elige qué aspecto de
/// cada paso se ve y los nombres accesibles; el control sigue montado entre un paso y otro.
/// </summary>
/// <remarks>
/// Al avanzar de Colocar a Confirmar, en cadena y en menos de medio segundo: Colocar pasa a hecho (fundido y el check
/// con un pequeño rebote), una línea en tinta recorre el separador hacia Firmar y se desvanece, y Firmar se vuelve el
/// paso actual creciendo un poco. Al volver, el camino inverso sin la línea. Con movimiento reducido, sin animación;
/// tampoco la hay al montar la franja (al entrar al flujo o volver a él desde otra pantalla).
/// </remarks>
public sealed partial class IndicadorDePasos : UserControl
{
    /// <summary>Propiedad de dependencia de <see cref="PasoActual"/>.</summary>
    public static readonly DependencyProperty PasoActualProperty = DependencyProperty.Register(
        nameof(PasoActual), typeof(int), typeof(IndicadorDePasos),
        new PropertyMetadata(2, (d, e) => ((IndicadorDePasos)d).Aplicar((int)e.OldValue)));


    private Storyboard? _animacion;

    public IndicadorDePasos()
    {
        InitializeComponent();
        AutomationProperties.SetName(Franja, TextosDeLosPasos.Pasos);
        NombreAbrir.Text = TextosDeLosPasos.Abrir;
        NombreColocarActual.Text = NombreColocarHecho.Text = TextosDeLosPasos.Colocar;
        NombreFirmarPendiente.Text = NombreFirmarActual.Text = TextosDeLosPasos.Firmar;
        Aplicar(PasoActual);
    }

    /// <summary>El paso en que está el usuario: 2 (Colocar) o 3 (Firmar).</summary>
    public int PasoActual
    {
        get => (int)GetValue(PasoActualProperty);
        set => SetValue(PasoActualProperty, value);
    }

    private void Aplicar(int pasoAnterior)
    {
        var enConfirmar = PasoActual >= 3;
        var cambia = enConfirmar != pasoAnterior >= 3;

        AutomationProperties.SetName(PasoAbrir, TextosDeLosPasos.Accesible(TextosDeLosPasos.Abrir, EstadoDePaso.Hecho));
        AutomationProperties.SetName(
            PasoColocar,
            TextosDeLosPasos.Accesible(TextosDeLosPasos.Colocar, enConfirmar ? EstadoDePaso.Hecho : EstadoDePaso.Actual));
        AutomationProperties.SetName(
            PasoFirmar,
            TextosDeLosPasos.Accesible(TextosDeLosPasos.Firmar, enConfirmar ? EstadoDePaso.Actual : EstadoDePaso.Pendiente));

        _animacion?.Stop();
        _animacion = null;

        // El estado final se fija siempre; la animación, si la hay, solo lleva hasta él.
        PonerEstado(enConfirmar);
        if (cambia && IsLoaded && !App.Services.GetRequiredService<Movimiento>().Reducido)
        {
            _animacion = enConfirmar ? Avanzar() : Retroceder();
            _animacion.Begin();
        }
    }

    private void PonerEstado(bool enConfirmar)
    {
        double hecho = enConfirmar ? 1 : 0, actual = 1 - hecho;

        FondoActualColocar.Opacity = NumeroColocar.Opacity = NombreColocarActual.Opacity = actual;
        FondoHechoColocar.Opacity = CheckColocar.Opacity = NombreColocarHecho.Opacity = hecho;
        EscalaCheckColocar.ScaleX = EscalaCheckColocar.ScaleY = 1;

        BordeFirmar.Opacity = NumeroFirmarPendiente.Opacity = NombreFirmarPendiente.Opacity = actual;
        ActualFirmar.Opacity = NombreFirmarActual.Opacity = hecho;
        EscalaFirmar.ScaleX = EscalaFirmar.ScaleY = 1;

        Recorrido.Opacity = 0;
        EscalaRecorrido.ScaleX = 0;
    }

    /// <summary>De Colocar a Confirmar: Colocar se da por hecho, la línea recorre el separador y Firmar pasa a actual.</summary>
    private Storyboard Avanzar()
    {
        var s = new Storyboard();

        // Colocar, hecho (0–260 ms).
        Fundir(s, FondoActualColocar, 1, 0, 0, 180);
        Fundir(s, NumeroColocar, 1, 0, 0, 120);
        Fundir(s, FondoHechoColocar, 0, 1, 0, 180);
        Fundir(s, NombreColocarActual, 1, 0, 0, 180);
        Fundir(s, NombreColocarHecho, 0, 1, 0, 180);
        Fundir(s, CheckColocar, 0, 1, 60, 140);
        Escalar(s, EscalaCheckColocar, 0.4, 60, 260);

        // La línea en tinta recorre el separador y se desvanece (80–440 ms).
        Animar(s, EscalaRecorrido, nameof(ScaleTransform.ScaleX), 0, 1, 80, 220, Suave());
        var estela = new DoubleAnimationUsingKeyFrames();
        estela.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = Ms(0), Value = 0 });
        estela.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = Ms(80), Value = 1 });
        estela.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = Ms(300), Value = 1 });
        estela.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = Ms(440), Value = 0, EasingFunction = Suave() });
        Agregar(s, estela, Recorrido, nameof(UIElement.Opacity));

        // Firmar, el paso actual (200–480 ms).
        Fundir(s, BordeFirmar, 1, 0, 200, 140);
        Fundir(s, NumeroFirmarPendiente, 1, 0, 200, 100);
        Fundir(s, NombreFirmarPendiente, 1, 0, 200, 180);
        Fundir(s, ActualFirmar, 0, 1, 220, 160);
        Fundir(s, NombreFirmarActual, 0, 1, 220, 180);
        Escalar(s, EscalaFirmar, 0.6, 220, 260);

        return s;
    }

    /// <summary>De Confirmar a Colocar: Firmar vuelve a pendiente y Colocar a actual.</summary>
    private Storyboard Retroceder()
    {
        var s = new Storyboard();

        Fundir(s, ActualFirmar, 1, 0, 0, 160);
        Fundir(s, NombreFirmarActual, 1, 0, 0, 160);
        Fundir(s, BordeFirmar, 0, 1, 0, 160);
        Fundir(s, NumeroFirmarPendiente, 0, 1, 0, 160);
        Fundir(s, NombreFirmarPendiente, 0, 1, 0, 160);

        Fundir(s, FondoHechoColocar, 1, 0, 100, 160);
        Fundir(s, CheckColocar, 1, 0, 100, 100);
        Fundir(s, NombreColocarHecho, 1, 0, 100, 160);
        Fundir(s, FondoActualColocar, 0, 1, 100, 160);
        Fundir(s, NumeroColocar, 0, 1, 140, 140);
        Fundir(s, NombreColocarActual, 0, 1, 100, 160);

        return s;
    }

    private static void Fundir(Storyboard s, UIElement elemento, double desde, double hasta, int inicioMs, int duracionMs) =>
        Animar(s, elemento, nameof(UIElement.Opacity), desde, hasta, inicioMs, duracionMs, Suave());

    private static void Escalar(Storyboard s, ScaleTransform escala, double desde, int inicioMs, int duracionMs)
    {
        Animar(s, escala, nameof(ScaleTransform.ScaleX), desde, 1, inicioMs, duracionMs, Rebote());
        Animar(s, escala, nameof(ScaleTransform.ScaleY), desde, 1, inicioMs, duracionMs, Rebote());
    }

    // Fotogramas y no DoubleAnimation con BeginTime: mientras espera su turno, el elemento sigue en «desde» y no
    // enseña antes de tiempo el estado final, que ya es su valor local.
    private static void Animar(
        Storyboard s, DependencyObject objetivo, string propiedad, double desde, double hasta, int inicioMs, int duracionMs, EasingFunctionBase curva)
    {
        var animacion = new DoubleAnimationUsingKeyFrames();
        animacion.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = Ms(0), Value = desde });
        animacion.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = Ms(inicioMs), Value = desde });
        animacion.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = Ms(inicioMs + duracionMs), Value = hasta, EasingFunction = curva });
        Agregar(s, animacion, objetivo, propiedad);
    }

    private static void Agregar(Storyboard s, Timeline animacion, DependencyObject objetivo, string propiedad)
    {
        Storyboard.SetTarget(animacion, objetivo);
        Storyboard.SetTargetProperty(animacion, propiedad);
        s.Children.Add(animacion);
    }

    private static CubicEase Suave() => new() { EasingMode = EasingMode.EaseOut };

    private static BackEase Rebote() => new() { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 };

    private static KeyTime Ms(int ms) => KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms));
}
