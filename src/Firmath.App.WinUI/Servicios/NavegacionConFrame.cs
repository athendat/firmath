// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.WinUI.Vistas;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// <see cref="INavigationService"/> sobre el <see cref="Frame"/> de la ventana principal. Las reglas
/// de la pila son las de Presentation; aquí solo se reflejan en el Frame. Cada página recibe su
/// ViewModel como parámetro de navegación, y al volver el Frame se lo devuelve. Los pasos seguidos del flujo de
/// firma (Colocar y Confirmar) son una sola entrada del Frame, <see cref="FlujoDeFirmaPage"/>: entre ellos solo
/// cambia el Frame interior de esa página, bajo la franja de pasos fija. Tras cada cambio, la ventana
/// muestra u oculta la barra lateral y marca el destino actual; elegir un destino en ella lleva a él.
/// </summary>
public sealed class NavegacionConFrame : NavegacionBase
{
    // ViewModel → página. Cada pantalla nueva se añade aquí; los pasos del flujo de firma, en FlujoDeFirmaPage.
    private static readonly Dictionary<Type, Type> Paginas = new()
    {
        [typeof(MesaViewModel)] = typeof(MesaPage),
        [typeof(ImportarCertificadoViewModel)] = typeof(ImportarCertificadoPage),
        [typeof(FirmadoViewModel)] = typeof(FirmadoPage),
        [typeof(AceptacionViewModel)] = typeof(AceptacionPage),
        [typeof(BienvenidaViewModel)] = typeof(BienvenidaPage),
        [typeof(CrearFirmaViewModel)] = typeof(CrearFirmaPage),
        [typeof(AjustesViewModel)] = typeof(AjustesPage),
        [typeof(Firmath.Presentation.Verificar.VerificarViewModel)] = typeof(VerificarPage),
        [typeof(CertificadosViewModel)] = typeof(CertificadosPage),
    };

    private readonly MainWindow _ventana;
    private readonly Movimiento _movimiento;

    // Los ViewModels de la pila, del fondo a la cima, tal como los dejó la última navegación.
    private readonly List<object> _pila = [];

    // Las entradas del Frame: la página actual es la última y las demás, su BackStack, en el mismo orden.
    private readonly List<Entrada> _entradas = [];

    public NavegacionConFrame(IServiceProvider servicios, MainWindow ventana, Movimiento movimiento)
        : base(servicios.GetRequiredService)
    {
        _ventana = ventana;
        _movimiento = movimiento;
        _ventana.DestinoElegido += (_, destino) => _ = IrADestinoAsync(destino);
    }

    private Frame Marco => _ventana.Marco;

    protected override Task MostrarAsync(CambioDeNavegacion cambio)
    {
        ArgumentNullException.ThrowIfNull(cambio);

        // La pila de ViewModels tras el cambio: se retiran las de la cima y, si es nueva, se pone la visible.
        _pila.RemoveRange(_pila.Count - Math.Min(cambio.Retiradas, _pila.Count), Math.Min(cambio.Retiradas, _pila.Count));
        if (cambio.Nueva || _pila.Count == 0 || !ReferenceEquals(_pila[^1], cambio.ViewModelVisible))
        {
            _pila.Add(cambio.ViewModelVisible);
        }

        var antes = _entradas.ToList();
        var visibleAntes = antes.Count > 0 ? antes[^1].Visible : null;
        var despues = Agrupar(antes);

        // Cuántas entradas del fondo siguen siendo las mismas.
        var comunes = 0;
        while (comunes < antes.Count && comunes < despues.Count && ReferenceEquals(antes[comunes], despues[comunes]))
        {
            comunes++;
        }

        _entradas.Clear();
        _entradas.AddRange(despues);

        if (comunes == despues.Count && comunes == antes.Count)
        {
            // La misma página: dentro del flujo de firma cambia el paso, bajo la franja.
            var cima = despues[^1];
            if (cima.EsFlujo && !ReferenceEquals(visibleAntes, cima.Visible) && Marco.Content is FlujoDeFirmaPage flujo)
            {
                flujo.Mostrar(cima.Visible, _movimiento.TransicionDentroDelFlujo(adelante: cambio.Nueva));
            }
        }
        else if (comunes == despues.Count)
        {
            // Se vuelve a una página que ya estaba debajo: se quitan las de en medio y se vuelve a ella.
            QuitarDeLaCima(antes.Count - 1 - despues.Count);
            Marco.GoBack(_movimiento.TransicionDePaso());
        }
        else
        {
            // Una página nueva encima de las comunes; las que no siguen se quitan de la BackStack.
            var cima = despues[^1];
            Marco.Navigate(cima.EsFlujo ? typeof(FlujoDeFirmaPage) : Paginas[cima.Visible.GetType()], cima.Parametro, _movimiento.TransicionDePaso());
            QuitarDeLaCima(antes.Count - comunes);
        }

        _ventana.MostrarBarra(NavegacionPrincipalVisible, DestinoActual);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Agrupa la pila en entradas del Frame: los pasos seguidos del flujo de firma van juntos en una. Reutiliza las
    /// entradas de <paramref name="antes"/> que empiezan por el mismo ViewModel, para que la misma página siga siendo
    /// la misma entrada.
    /// </summary>
    private List<Entrada> Agrupar(List<Entrada> antes)
    {
        var grupos = new List<List<object>>();
        foreach (var viewModel in _pila)
        {
            if (FlujoDeFirmaPage.EsUnPaso(viewModel) && grupos.Count > 0 && FlujoDeFirmaPage.EsUnPaso(grupos[^1][0]))
            {
                grupos[^1].Add(viewModel);
            }
            else
            {
                grupos.Add([viewModel]);
            }
        }

        var entradas = new List<Entrada>(grupos.Count);
        for (var i = 0; i < grupos.Count; i++)
        {
            var entrada = i < antes.Count && ReferenceEquals(antes[i].Primero, grupos[i][0])
                ? antes[i]
                : new Entrada(FlujoDeFirmaPage.EsUnPaso(grupos[i][0]));
            entrada.Poner(grupos[i]);
            entradas.Add(entrada);
        }

        return entradas;
    }

    private void QuitarDeLaCima(int entradas)
    {
        var pila = Marco.BackStack;
        for (var i = 0; i < entradas && pila.Count > 0; i++)
        {
            pila.RemoveAt(pila.Count - 1);
        }
    }

    /// <summary>Una página del Frame: una pantalla, o los pasos seguidos del flujo de firma.</summary>
    private sealed class Entrada(bool esFlujo)
    {
        private readonly TramoDelFlujo _tramo = new();

        public bool EsFlujo { get; } = esFlujo;

        public object Primero => _tramo.ViewModels[0];

        public object Visible => _tramo.Visible;

        /// <summary>Lo que recibe la página: el tramo del flujo (que se actualiza) o el ViewModel de la pantalla.</summary>
        public object Parametro => EsFlujo ? _tramo : Visible;

        public void Poner(List<object> viewModels)
        {
            _tramo.ViewModels.Clear();
            _tramo.ViewModels.AddRange(viewModels);
        }
    }
}
