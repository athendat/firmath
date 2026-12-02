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

/// <summary>
/// Un ViewModel que puede cerrar algo de su pantalla con «Atrás» antes de dejarla (por ejemplo, una confirmación abierta).
/// Con el botón Atrás de Android, si lo consume, la pantalla se queda.
/// </summary>
public interface IAtrasConsumible
{
    /// <summary>Si hay algo que cerrar, lo cierra y devuelve verdadero; si no, devuelve falso y «Atrás» sigue su curso.</summary>
    bool AlPulsarAtras();
}

/// <summary>
/// Un ViewModel cuya pantalla no se puede dejar con «Atrás» mientras <see cref="BloqueaVolver"/> sea verdadero (por
/// ejemplo, la aceptación de los textos legales: hasta aceptarlos no se usa la app). Con el botón Atrás de Android,
/// la app sale en lugar de volver.
/// </summary>
public interface IBloqueaVolver
{
    /// <summary>Si ahora mismo no se puede volver desde esta pantalla.</summary>
    bool BloqueaVolver { get; }
}
