// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Navegacion;

/// <summary>
/// Navegación por ViewModel. La pila tiene una sola rama y su raíz es siempre la Mesa:
/// Mesa → Colocar → Confirmar → Firmado, y Verificar, Mis certificados y Ajustes se abren
/// sobre la Mesa y vuelven a ella. Esos tres y la Mesa son las secciones
/// (<see cref="DestinoPrincipal"/>): elegir uno reemplaza lo que haya sobre la Mesa.
/// </summary>
public interface INavigationService
{
    /// <summary>Los ViewModels de la pila, de la Mesa (primero) a la pantalla visible (último).</summary>
    IReadOnlyList<Type> Pila { get; }

    /// <summary>
    /// Si hay alguna pantalla por debajo de la visible y la visible deja volver (<see cref="IBloqueaVolver"/>). Si no, volver
    /// y volver a la Mesa no hacen nada.
    /// </summary>
    bool PuedeVolver { get; }

    /// <summary>Muestra la Mesa como raíz de la pila. Las apps lo llaman una vez al arrancar.</summary>
    Task IniciarAsync();

    /// <summary>
    /// Abre la pantalla de <typeparamref name="TViewModel"/> encima de la visible y le entrega
    /// <paramref name="parametro"/> si implementa <see cref="INavegable"/>. Si la pantalla ya
    /// estaba en la pila, se retiran ella y las que tenía encima antes de abrirla de nuevo; si
    /// implementa <see cref="IVaciaLaPila"/>, la pila se vacía hasta la Mesa antes de abrirla.
    /// </summary>
    Task NavigateTo<TViewModel>(object? parametro = null)
        where TViewModel : class;

    /// <summary>
    /// «Atrás» del sistema, antes de volver: si la pantalla visible lo consume (<see cref="IAtrasConsumible"/>, por ejemplo
    /// para cerrar una confirmación), devuelve verdadero y no sale de ella.
    /// </summary>
    bool ConsumirAtras();

    /// <summary>Retira la pantalla visible. En la Mesa no hace nada.</summary>
    Task VolverAsync();

    /// <summary>Vacía la pila hasta la Mesa.</summary>
    Task VolverALaMesaAsync();

    /// <summary>
    /// Lleva a una sección (la barra lateral de Windows): reemplaza todo lo que haya sobre la Mesa por ese
    /// destino, sin apilarlo encima de lo anterior. <see cref="DestinoPrincipal.Firmar"/> deja solo la Mesa. Si ya es la
    /// pantalla visible, no hace nada.
    /// </summary>
    Task IrADestinoAsync(DestinoPrincipal destino);

    /// <summary>
    /// Si se ve la navegación principal (la barra lateral de Windows, la barra inferior o el riel de Android): solo cuando la pila no tiene más que secciones. Se oculta en la
    /// configuración inicial (Bienvenida, Importar certificado, Crear mi firma) y en el flujo de firma (Colocar,
    /// Confirmar, Firmado), también cuando desde ellos se abre de paso un destino (por ejemplo, Ver firmas en Colocar).
    /// </summary>
    bool NavegacionPrincipalVisible { get; }

    /// <summary>La sección que se ve, para marcarlo en la barra; nulo si la barra no se ve.</summary>
    DestinoPrincipal? DestinoActual { get; }
}
