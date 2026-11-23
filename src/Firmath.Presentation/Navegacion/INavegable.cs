// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

namespace Firmath.Presentation.Navegacion;

/// <summary>Un ViewModel que recibe el parámetro con el que se navegó a su pantalla.</summary>
public interface INavegable
{
    /// <summary>Se llama al abrir la pantalla, antes de mostrarla.</summary>
    Task AlLlegarAsync(object? parametro);
}

/// <summary>
/// Un ViewModel que cierra un flujo: al navegar a él, la pila se vacía hasta la Mesa y
/// "volver" lleva a la Mesa (por ejemplo, Firmado).
/// </summary>
#pragma warning disable CA1040 // Interfaz de marca: la regla de la pila depende solo del tipo.
public interface IVaciaLaPila;
#pragma warning restore CA1040

/// <summary>Un ViewModel que se pone al día cuando se vuelve a su pantalla desde otra que tenía encima.</summary>
public interface IAlVolver
{
    /// <summary>Se llama al volver a mostrar la pantalla (por ejemplo, tras "Cambiar apariencia").</summary>
    void AlVolver();
}
