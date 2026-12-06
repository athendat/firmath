// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Navegacion;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Firmath.App.WinUI.Vistas;

/// <summary>
/// La franja de pasos del flujo de firma. <see cref="PasoActual"/> (2 en Colocar, 3 en Confirmar) elige el estado visual
/// y los nombres accesibles; el control sigue montado entre un paso y otro.
/// </summary>
public sealed partial class IndicadorDePasos : UserControl
{
    /// <summary>Propiedad de dependencia de <see cref="PasoActual"/>.</summary>
    public static readonly DependencyProperty PasoActualProperty = DependencyProperty.Register(
        nameof(PasoActual), typeof(int), typeof(IndicadorDePasos),
        new PropertyMetadata(2, (d, _) => ((IndicadorDePasos)d).Aplicar()));

    public IndicadorDePasos()
    {
        InitializeComponent();
        AutomationProperties.SetName(Franja, TextosDeLosPasos.Pasos);
        NombreAbrir.Text = TextosDeLosPasos.Abrir;
        NombreColocar.Text = TextosDeLosPasos.Colocar;
        NombreFirmar.Text = TextosDeLosPasos.Firmar;
        Aplicar();
    }

    /// <summary>El paso en que está el usuario: 2 (Colocar) o 3 (Firmar).</summary>
    public int PasoActual
    {
        get => (int)GetValue(PasoActualProperty);
        set => SetValue(PasoActualProperty, value);
    }

    private void Aplicar()
    {
        var enConfirmar = PasoActual >= 3;
        VisualStateManager.GoToState(this, enConfirmar ? "EnConfirmar" : "EnColocar", false);
        AutomationProperties.SetName(PasoAbrir, TextosDeLosPasos.Accesible(TextosDeLosPasos.Abrir, EstadoDePaso.Hecho));
        AutomationProperties.SetName(
            PasoColocar,
            TextosDeLosPasos.Accesible(TextosDeLosPasos.Colocar, enConfirmar ? EstadoDePaso.Hecho : EstadoDePaso.Actual));
        AutomationProperties.SetName(
            PasoFirmar,
            TextosDeLosPasos.Accesible(TextosDeLosPasos.Firmar, enConfirmar ? EstadoDePaso.Actual : EstadoDePaso.Pendiente));
    }
}
