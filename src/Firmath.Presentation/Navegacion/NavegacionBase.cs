// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Mesa;

namespace Firmath.Presentation.Navegacion;

/// <summary>
/// Las reglas de la pila de navegación, compartidas por todas las plataformas. Cada app solo
/// traduce cada <see cref="CambioDeNavegacion"/> a sus páginas (Frame en WinUI, Shell en MAUI).
/// </summary>
public abstract class NavegacionBase : INavigationService
{
    // Sección → su ViewModel.
    private static readonly Dictionary<DestinoPrincipal, Type> Destinos = new()
    {
        [DestinoPrincipal.Firmar] = typeof(MesaViewModel),
        [DestinoPrincipal.Verificar] = typeof(Verificar.VerificarViewModel),
        [DestinoPrincipal.MisCertificados] = typeof(Certificados.CertificadosViewModel),
        [DestinoPrincipal.Ajustes] = typeof(Ajustes.AjustesViewModel),
    };

    private readonly Func<Type, object> _crearViewModel;
    private readonly List<object> _pila = [];

    /// <param name="crearViewModel">Crea el ViewModel de un tipo (normalmente, desde DI).</param>
    protected NavegacionBase(Func<Type, object> crearViewModel)
    {
        ArgumentNullException.ThrowIfNull(crearViewModel);
        _crearViewModel = crearViewModel;
    }

    /// <inheritdoc />
    public IReadOnlyList<Type> Pila => _pila.Count == 0
        ? [typeof(MesaViewModel)]
        : _pila.Select(vm => vm.GetType()).ToArray();

    /// <inheritdoc />
    public bool PuedeVolver => _pila.Count > 1 && _pila[^1] is not IBloqueaVolver { BloqueaVolver: true };

    /// <inheritdoc />
    public async Task IniciarAsync()
    {
        var retiradas = _pila.Count;
        _pila.Clear();
        var mesa = _crearViewModel(typeof(MesaViewModel));
        _pila.Add(mesa);
        RecargarSiEsLaMesa(mesa);
        await MostrarAsync(new CambioDeNavegacion(retiradas, Nueva: true, mesa)).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public async Task NavigateTo<TViewModel>(object? parametro = null)
        where TViewModel : class
    {
        if (typeof(TViewModel) == typeof(MesaViewModel))
        {
            await VolverALaMesaAsync().ConfigureAwait(true);
            return;
        }

        if (_pila.Count == 0)
        {
            throw new InvalidOperationException("Llama a IniciarAsync antes de navegar.");
        }

        var viewModel = _crearViewModel(typeof(TViewModel));
        if (viewModel is INavegable navegable)
        {
            await navegable.AlLlegarAsync(parametro).ConfigureAwait(true);
        }

        // Una sola rama: se retira lo que haya encima de la Mesa (si la pantalla cierra el
        // flujo) o la propia pantalla y lo que tenga encima (si ya estaba en la pila).
        var desde = viewModel is IVaciaLaPila
            ? 1
            : _pila.FindIndex(1, vm => vm.GetType() == typeof(TViewModel));
        var retiradas = desde > 0 ? _pila.Count - desde : 0;
        if (retiradas > 0)
        {
            _pila.RemoveRange(desde, retiradas);
        }

        _pila.Add(viewModel);
        await MostrarAsync(new CambioDeNavegacion(retiradas, Nueva: true, viewModel)).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public bool ConsumirAtras() => _pila.Count > 0 && _pila[^1] is IAtrasConsumible consumible && consumible.AlPulsarAtras();

    /// <inheritdoc />
    public async Task VolverAsync()
    {
        if (!PuedeVolver)
        {
            return;
        }

        _pila.RemoveAt(_pila.Count - 1);
        RecargarSiEsLaMesa(_pila[^1]);
        (_pila[^1] as IAlVolver)?.AlVolver();
        await MostrarAsync(new CambioDeNavegacion(1, Nueva: false, _pila[^1])).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public async Task VolverALaMesaAsync()
    {
        if (!PuedeVolver)
        {
            return;
        }

        var retiradas = _pila.Count - 1;
        _pila.RemoveRange(1, retiradas);
        RecargarSiEsLaMesa(_pila[0]);
        await MostrarAsync(new CambioDeNavegacion(retiradas, Nueva: false, _pila[0])).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public bool NavegacionPrincipalVisible => Pila.All(tipo => Destinos.ContainsValue(tipo));

    /// <inheritdoc />
    public DestinoPrincipal? DestinoActual => NavegacionPrincipalVisible
        ? Destinos.First(d => d.Value == Pila[^1]).Key
        : null;

    /// <inheritdoc />
    public async Task IrADestinoAsync(DestinoPrincipal destino)
    {
        var tipo = Destinos[destino];
        if (tipo == typeof(MesaViewModel))
        {
            await VolverALaMesaAsync().ConfigureAwait(true);
            return;
        }

        if (_pila.Count == 0)
        {
            throw new InvalidOperationException("Llama a IniciarAsync antes de navegar.");
        }

        if (_pila.Count == 2 && _pila[1].GetType() == tipo)
        {
            return;
        }

        var viewModel = _crearViewModel(tipo);
        if (viewModel is INavegable navegable)
        {
            await navegable.AlLlegarAsync(null).ConfigureAwait(true);
        }

        var retiradas = _pila.Count - 1;
        _pila.RemoveRange(1, retiradas);
        _pila.Add(viewModel);
        await MostrarAsync(new CambioDeNavegacion(retiradas, Nueva: true, viewModel)).ConfigureAwait(true);
    }

    /// <summary>
    /// La Mesa es una instancia única: sus recientes pueden haber cambiado mientras estaba en segundo plano
    /// (un firmado nuevo, un archivo que ya no existe), así que se relee cada vez que vuelve a mostrarse.
    /// </summary>
    private static void RecargarSiEsLaMesa(object viewModel)
    {
        if (viewModel is MesaViewModel mesa)
        {
            mesa.RecargarRecientes();
        }
    }

    /// <summary>Aplica el cambio a las páginas de la plataforma.</summary>
    protected abstract Task MostrarAsync(CambioDeNavegacion cambio);
}
